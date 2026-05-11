import { Button, Card, Checkbox, Group, Modal, Stack, Text, Textarea, Title } from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { useParams } from "react-router-dom";
import { api, getAccessToken } from "../api/client";

type Req = { id: string; text: string };

type Detail = {
  id: string;
  title: string;
  description?: string;
  place?: string;
  startAtUtc: string;
  endAtUtc: string;
  participantCount: number;
  requirements: Req[];
};

type Comment = { id: string; authorName: string; body: string; createdAtUtc: string };

export function EventDetailPage() {
  const { id } = useParams();
  const qc = useQueryClient();
  const [joinOpen, setJoinOpen] = useState(false);
  const [selectedReq, setSelectedReq] = useState<Record<string, boolean>>({});
  const [leaveOpen, setLeaveOpen] = useState(false);
  const [leaveReason, setLeaveReason] = useState("");

  const eventQ = useQuery({
    enabled: !!id,
    queryKey: ["event", id],
    queryFn: async () => {
      const { data } = await api.get<Detail>(`/api/v1/public/events/${id}`);
      return data;
    }
  });

  const commentsQ = useQuery({
    enabled: !!id,
    queryKey: ["comments", id],
    queryFn: async () => {
      const { data } = await api.get<Comment[]>(`/api/v1/events/${id}/comments`);
      return data;
    }
  });

  const join = useMutation({
    mutationFn: async () => {
      const requirementIds = (eventQ.data?.requirements ?? [])
        .filter((r) => selectedReq[r.id])
        .map((r) => r.id);
      await api.post(`/api/v1/events/${id}/participation`, { requirementIds });
    },
    onSuccess: async () => {
      notifications.show({ title: "Готово", message: "Вы записаны" });
      setJoinOpen(false);
      await qc.invalidateQueries({ queryKey: ["event", id] });
    },
    onError: (e: unknown) => {
      const msg = e instanceof Error ? e.message : "Ошибка";
      notifications.show({ color: "red", title: "Ошибка", message: msg });
    }
  });

  const leave = useMutation({
    mutationFn: async () => {
      await api.delete(`/api/v1/events/${id}/participation`, { params: { reason: leaveReason || undefined } });
    },
    onSuccess: async () => {
      notifications.show({ title: "Участие отменено", message: "Запись снята." });
      setLeaveOpen(false);
      await qc.invalidateQueries({ queryKey: ["event", id] });
    }
  });

  const postComment = useMutation({
    mutationFn: async (body: string) => {
      await api.post(`/api/v1/events/${id}/comments`, { body });
    },
    onSuccess: async () => {
      await qc.invalidateQueries({ queryKey: ["comments", id] });
    }
  });

  const [commentBody, setCommentBody] = useState("");

  if (!id) return <Text>Некорректная ссылка</Text>;
  if (eventQ.isLoading) return <Text>Загрузка…</Text>;
  if (eventQ.isError || !eventQ.data) return <Text c="red">Мероприятие не найдено</Text>;
  const e = eventQ.data;
  const authed = !!getAccessToken();

  const openJoin = () => {
    if (!authed) {
      notifications.show({ color: "yellow", title: "Нужен вход", message: "Войдите, чтобы участвовать." });
      return;
    }
    if (e.requirements.length) {
      const init: Record<string, boolean> = {};
      e.requirements.forEach((r) => {
        init[r.id] = false;
      });
      setSelectedReq(init);
      setJoinOpen(true);
    } else {
      join.mutate();
    }
  };

  const confirmJoin = () => {
    const requirementIds = e.requirements.filter((r) => selectedReq[r.id]).map((r) => r.id);
    if (requirementIds.length !== e.requirements.length) {
      notifications.show({ color: "red", title: "Требования", message: "Отметьте все требования." });
      return;
    }
    join.mutate();
  };

  return (
    <Stack>
      <Title order={2}>{e.title}</Title>
      <Text c="dimmed">
        {new Date(e.startAtUtc).toLocaleString()} — {e.place}
      </Text>
      <Text>{e.description}</Text>
      <Text size="sm">Участников: {e.participantCount}</Text>
      <Group>
        <Button onClick={openJoin} disabled={join.isPending}>
          Участвую
        </Button>
        <Button variant="light" onClick={() => setLeaveOpen(true)} disabled={!authed}>
          Отменить участие
        </Button>
        <Button variant="subtle" component="a" href={`/albums`}>
          Альбомы
        </Button>
      </Group>

      <Modal opened={joinOpen} onClose={() => setJoinOpen(false)} title="Требования">
        <Stack>
          {e.requirements.map((r) => (
            <Checkbox
              key={r.id}
              label={r.text}
              checked={!!selectedReq[r.id]}
              onChange={(ev) => setSelectedReq((s) => ({ ...s, [r.id]: ev.currentTarget.checked }))}
            />
          ))}
          <Button onClick={confirmJoin}>Подтвердить</Button>
        </Stack>
      </Modal>

      <Modal opened={leaveOpen} onClose={() => setLeaveOpen(false)} title="Отмена участия">
        <Stack>
          <Textarea label="Причина (необязательно)" value={leaveReason} onChange={(ev) => setLeaveReason(ev.currentTarget.value)} />
          <Button color="red" onClick={() => leave.mutate()} loading={leave.isPending}>
            Отменить
          </Button>
        </Stack>
      </Modal>

      <Title order={4}>Комментарии</Title>
      {commentsQ.data?.map((c) => (
        <Card key={c.id} withBorder bg="#FFFFFF">
          <Text fw={600}>{c.authorName}</Text>
          <Text size="sm">{c.body}</Text>
        </Card>
      ))}

      {authed && (
        <Stack>
          <Textarea label="Новый комментарий" value={commentBody} onChange={(ev) => setCommentBody(ev.currentTarget.value)} />
          <Button
            onClick={() => {
              if (!commentBody.trim()) return;
              postComment.mutate(commentBody.trim());
              setCommentBody("");
            }}
            loading={postComment.isPending}
          >
            Отправить
          </Button>
        </Stack>
      )}
    </Stack>
  );
}
