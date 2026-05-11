import { Button, Card, Stack, Table, Text, Title } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { api } from "../../api/client";

type R = { id: string; title: string; fileName: string; createdAtUtc: string };

export function OfficeReportsPage() {
  const q = useQuery({
    queryKey: ["reports-office"],
    queryFn: async () => {
      const { data } = await api.get<R[]>("/api/v1/reports");
      return data;
    }
  });

  if (q.isLoading) return <Text>Загрузка…</Text>;
  if (q.isError) return <Text c="red">Нет доступа</Text>;

  return (
    <Stack>
      <Title order={3}>Отчёты (деканат)</Title>
      <Card withBorder bg="#FFFFFF">
        <Table>
          <Table.Thead>
            <Table.Tr>
              <Table.Th>Название</Table.Th>
              <Table.Th>Дата</Table.Th>
              <Table.Th />
            </Table.Tr>
          </Table.Thead>
          <Table.Tbody>
            {q.data?.map((r) => (
              <Table.Tr key={r.id}>
                <Table.Td>{r.title}</Table.Td>
                <Table.Td>{new Date(r.createdAtUtc).toLocaleString()}</Table.Td>
                <Table.Td>
                  <Button
                    size="xs"
                    onClick={async () => {
                      const res = await api.get(`/api/v1/reports/${r.id}/download`, { responseType: "blob" });
                      const url = window.URL.createObjectURL(new Blob([res.data]));
                      const a = document.createElement("a");
                      a.href = url;
                      a.download = r.fileName;
                      a.click();
                    }}
                  >
                    Скачать
                  </Button>
                </Table.Td>
              </Table.Tr>
            ))}
          </Table.Tbody>
        </Table>
      </Card>
    </Stack>
  );
}
