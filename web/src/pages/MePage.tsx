import { useEffect, useState } from "react";
import { Alert, Button, Stack, Text, Textarea, Title } from "@mantine/core";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { api } from "../api/client";

type Me = { id: string; email: string; roles: string[]; userType: string };

export function MePage() {
  const qc = useQueryClient();
  const meQ = useQuery({
    queryKey: ["me"],
    queryFn: async () => {
      const { data } = await api.get<Me>("/api/v1/me");
      return data;
    }
  });

  const profileQ = useQuery({
    queryKey: ["profile"],
    queryFn: async () => {
      const { data } = await api.get<{ volunteerAbout?: string; volunteerSkills?: string }>("/api/v1/me/profile");
      return data;
    }
  });

  const save = useMutation({
    mutationFn: async (body: { volunteerAbout?: string; volunteerSkills?: string }) => {
      await api.patch("/api/v1/me/profile", body);
    },
    onSuccess: () => qc.invalidateQueries({ queryKey: ["profile"] })
  });

  const [about, setAbout] = useState("");
  const [skills, setSkills] = useState("");

  useEffect(() => {
    if (profileQ.data) {
      setAbout(profileQ.data.volunteerAbout ?? "");
      setSkills(profileQ.data.volunteerSkills ?? "");
    }
  }, [profileQ.data]);

  if (meQ.isLoading) return <Text>Загрузка…</Text>;
  if (meQ.isError) return <Text>Войдите, чтобы открыть профиль</Text>;

  const me = meQ.data!;
  const pendingEmployee = me.userType === "Employee" && me.roles.length === 0;

  return (
    <Stack>
      <Title order={3}>Личный кабинет</Title>
      <Text>
        {me.email} · {me.userType}
      </Text>
      {pendingEmployee && (
        <Alert title="Ожидание" color="yellow">
          Ваш аккаунт ожидает назначения ролей администратором.
        </Alert>
      )}
      {me.userType === "Student" && (
        <>
          <Textarea label="О себе" value={about} onChange={(e) => setAbout(e.currentTarget.value)} />
          <Textarea label="Навыки" value={skills} onChange={(e) => setSkills(e.currentTarget.value)} />
          <Button onClick={() => save.mutate({ volunteerAbout: about, volunteerSkills: skills })} loading={save.isPending}>
            Сохранить профиль
          </Button>
        </>
      )}
    </Stack>
  );
}
