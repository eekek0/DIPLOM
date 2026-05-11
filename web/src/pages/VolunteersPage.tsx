import { Card, Stack, Table, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { api } from "../api/client";

type St = { userId: string; firstName: string; lastName: string; groupName?: string; about?: string; skills?: string };
type Staff = { userId: string; firstName: string; lastName: string; email: string; phone?: string };
type Dir = { students: St[]; staff?: Staff[] | null };

export function VolunteersPage() {
  const q = useQuery({
    queryKey: ["directory"],
    queryFn: async () => {
      const { data } = await api.get<Dir>("/api/v1/public/directory/users");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;

  return (
    <Stack>
      <Title order={2}>Наши волонтёры</Title>
      <Card withBorder bg="#FFFFFF">
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>ФИО</Table.Th>
              <Table.Th>Группа</Table.Th>
              <Table.Th>О себе / навыки</Table.Th>
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {q.data?.students.map((s) => (
              <Table.Tr key={s.userId}>
                <Table.Td>
                  {s.lastName} {s.firstName}
                </Table.Td>
                <Table.Td>{s.groupName ?? "—"}</Table.Td>
                <Table.Td>
                  <Text size="sm">{s.about ?? "—"}</Text>
                  <Text size="sm" c="dimmed">
                    {s.skills ?? ""}
                  </Text>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Card>
      {q.data?.staff && q.data.staff.length > 0 && (
        <>
          <Title order={4}>Контакты сотрудников</Title>
          <Card withBorder bg="#E7F5FF">
            <Table>
              <Table.Tbody>
                {q.data.staff.map((s) => (
                  <Table.Tr key={s.userId}>
                    <Table.Td>
                      {s.lastName} {s.firstName}
                    </Table.Td>
                    <Table.Td>{s.email}</Table.Td>
                    <Table.Td>{s.phone ?? "—"}</Table.Td>
                  </Table.Tr>
                ))}
              </Table.Tbody>
            </Table>
          </Card>
        </>
      )}
    </Stack>
  );
}
