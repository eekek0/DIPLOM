import { Card, Image, SimpleGrid, Stack, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { useParams } from "react-router-dom";
import { api } from "../api/client";

type Photo = { id: string; url: string; uploadedByName: string; uploadedAtUtc: string };
type Album = { id: string; eventTitle: string; photos: Photo[] };

export function AlbumDetailPage() {
  const { id } = useParams();
  const q = useQuery({
    queryKey: ["album", id],
    queryFn: async () => {
      const { data } = await api.get<Album>(`/api/v1/public/albums/${id}`);
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;
  if (q.isError || !q.data) return <Text c="red">Альбом не найден</Text>;

  return (
    <Stack>
      <Title order={2}>{q.data.eventTitle}</Title>
      <SimpleGrid cols={{ base: 1, sm: 2, md: 3 }}>
        {q.data.photos.map((p) => (
          <Card key={p.id} withBorder bg="#FFFFFF" padding="xs">
            <Image src={p.url} alt="" radius="sm" />
            <Text size="xs" mt="xs">
              {p.uploadedByName}
            </Text>
          </Card>
        ))}
      </SimpleGrid>
    </Stack>
  );
}
