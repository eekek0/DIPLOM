import { Card, Stack, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";

type C = { id: string; title: string; type: string; startUtc: string; endUtc: string };

export function DonationsPage() {
  const q = useQuery({
    queryKey: ["donations"],
    queryFn: async () => {
      const { data } = await api.get<C[]>("/api/v1/public/donations/campaigns");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;

  return (
    <Stack>
      <Title order={2}>Пожертвования</Title>
      {q.data?.map((c) => (
        <Card key={c.id} withBorder bg="#FFFFFF">
          <Title order={4}>{c.title}</Title>
          <Text size="sm" c="dimmed">
            {c.type}
          </Text>
        </Card>
      ))}
    </Stack>
  );
}
