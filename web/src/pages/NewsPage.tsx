import { Anchor, Card, Stack, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";

type N = { id: string; title: string; summary?: string; articleUrl: string; displayDate: string; coverUrl?: string | null };

export function NewsPage() {
  const q = useQuery({
    queryKey: ["news"],
    queryFn: async () => {
      const { data } = await api.get<N[]>("/api/v1/public/news");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;

  return (
    <Stack>
      <Title order={2}>Новости</Title>
      {q.data?.map((n) => (
        <Card key={n.id} withBorder bg="#FFFFFF">
          <Title order={4}>{n.title}</Title>
          {n.summary && <Text size="sm">{n.summary}</Text>}
          <Anchor href={n.articleUrl} target="_blank" rel="noreferrer">
            Читать
          </Anchor>
        </Card>
      ))}
    </Stack>
  );
}
