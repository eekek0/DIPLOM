import { Card, Stack, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { api } from "../api/client";

type Ev = { id: string; title: string; startAtUtc: string; endAtUtc: string; place?: string };

export function EventsPage() {
  const q = useQuery({
    queryKey: ["public-events"],
    queryFn: async () => {
      const { data } = await api.get<Ev[]>("/api/v1/public/events");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;
  if (q.isError) return <Text c="red">Не удалось загрузить мероприятия</Text>;

  return (
    <Stack>
      <Title order={2}>Мероприятия</Title>
      {q.data?.map((e) => (
        <Card key={e.id} withBorder bg="#FFFFFF" component={Link} to={`/events/${e.id}`} style={{ textDecoration: "none" }}>
          <Title order={4} c="blue.7">
            {e.title}
          </Title>
          <Text size="sm" c="dimmed">
            {new Date(e.startAtUtc).toLocaleString()} — {e.place ?? "Место уточняется"}
          </Text>
        </Card>
      ))}
    </Stack>
  );
}
