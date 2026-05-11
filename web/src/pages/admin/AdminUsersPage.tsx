import { Badge, Button, Card, Group, MultiSelect, Stack, Table, Text, Title } from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState } from "react";
import { api } from "../../api/client";

type U = {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  userType: string;
  isBlocked: boolean;
  roles: string[];
};

const assignable = [
  { value: "VolunteerLeader", label: "Руководитель" },
  { value: "AcademicStaff", label: "Деканат" },
  { value: "Administrator", label: "Администратор" }
];

export function AdminUsersPage() {
  const qc = useQueryClient();
  const q = useQuery({
    queryKey: ["admin-users"],
    queryFn: async () => {
      const { data } = await api.get<U[]>("/api/v1/admin/users");
      return data;
    }
  });

  const [edit, setEdit] = useState<Record<string, string[]>>({});

  const saveRoles = useMutation({
    mutationFn: async ({ id, roles }: { id: string; roles: string[] }) => {
      await api.patch(`/api/v1/admin/users/${id}/roles`, { roles });
    },
    onSuccess: () => {
      notifications.show({ title: "Роли обновлены", message: "Изменения сохранены." });
      qc.invalidateQueries({ queryKey: ["admin-users"] });
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;
  if (q.isError) return <Text c="red">Нет доступа</Text>;

  return (
    <Stack>
      <Title order={3}>Пользователи</Title>
      <Card withBorder bg="#FFFFFF">
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Email</Table.Th>
              <Table.Th>Тип</Table.Th>
              <Table.Th>Роли</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {q.data?.map((u) => (
              <Table.Tr key={u.id}>
                <Table.Td>{u.email}</Table.Td>
                <Table.Td>{u.userType}</Table.Td>
                <Table.Td>
                  <Group gap="xs">
                    {u.roles.map((r) => (
                      <Badge key={r}>{r}</Badge>
                    ))}
                  </Group>
                </Table.Td>
                <Table.Td>
                  <Stack gap="xs">
                    <MultiSelect
                      data={assignable}
                      placeholder="Назначить роли"
                      value={edit[u.id] ?? u.roles.filter((r) => r !== "Volunteer")}
                      onChange={(v) => setEdit((s) => ({ ...s, [u.id]: v }))}
                    />
                    <Button
                      size="xs"
                      onClick={() =>
                        saveRoles.mutate({
                          id: u.id,
                          roles: edit[u.id] ?? u.roles.filter((r) => r !== "Volunteer")
                        })
                      }
                    >
                      Сохранить роли
                    </Button>
                  </Stack>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Card>
    </Stack>
  );
}
