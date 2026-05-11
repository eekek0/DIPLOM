import { Badge, Card, Stack, Table, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { api } from "../../api/client";

type Ev = { id: string; title: string; status: string; startAtUtc: string; endAtUtc: string };

export function LeaderEventsPage() {
  const q = useQuery({
    queryKey: ["leader-events"],
    queryFn: async () => {
      const { data } = await api.get<Ev[]>("/api/v1/events");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;
  if (q.isError) return <Text c="red">Нет доступа или ошибка API</Text>;

  return (
    <Stack>
      <Title order={3}>Мероприятия (руководитель)</Title>
      <Card withBorder bg="#FFFFFF">
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Название</Table.Th>
              <Table.Th>Статус</Table.Th>
              <Table.Th>Начало</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {q.data?.map((e) => (
              <Table.Tr key={e.id}>
                <Table.Td>{e.title}</Table.Td>
                <Table.Td>
                  <Badge>{e.status}</Badge>
                </Table.Td>
                <Table.Td>{new Date(e.startAtUtc).toLocaleString()}</Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Card>
      <Text size="sm" c="dimmed">
        Создание и закрытие мероприятий доступно через Swagger или расширение UI.
      </Text>
    </Stack>
  );
}
