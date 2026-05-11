import { Card, Group, Image, Stack, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { api } from "../api/client";

type A = { albumId: string; eventId: string; eventTitle: string; coverUrl?: string | null };

export function AlbumsPage() {
  const q = useQuery({
    queryKey: ["albums"],
    queryFn: async () => {
      const { data } = await api.get<A[]>("/api/v1/public/albums");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;

  return (
    <Stack>
      <Title order={2}>Альбомы</Title>
      {q.data?.map((a) => (
        <Card key={a.albumId} withBorder bg="#FFFFFF" component={Link} to={`/albums/${a.albumId}`} style={{ textDecoration: "none" }}>
          <Group justify="space-between">
            <div>
              <Title order={4}>{a.eventTitle}</Title>
              <Text size="sm" c="dimmed">
                Мероприятие
              </Text>
            </div>
            {a.coverUrl && <Image src={a.coverUrl} h={80} w={120} fit="cover" radius="sm" />}
          </Group>
        </Card>
      ))}
    </Stack>
  );
}
