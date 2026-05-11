import {
  Badge,
  Button,
  Group,
  Menu,
  PasswordInput,
  ScrollArea,
  Stack,
  Text,
  TextInput,
  Title,
} from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import axios from "axios";
import { setTokens } from "../api/client";

type DemoQuickLoginResponse = {
  enabled: boolean;
  password?: string;
  accounts?: { email: string; displayName: string; roleHint: string }[];
};

function apiBase(): string {
  return import.meta.env.VITE_API_URL?.trim() || "";
}

export function LoginPage() {
  const nav = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [loading, setLoading] = useState(false);
  const [demoQuick, setDemoQuick] = useState<DemoQuickLoginResponse | null>(null);

  useEffect(() => {
    const base = apiBase();
    const url = base ? `${base.replace(/\/$/, "")}/api/v1/auth/demo-quick-login` : "/api/v1/auth/demo-quick-login";
    axios
      .get<DemoQuickLoginResponse>(url)
      .then((r) => {
        if (r.data?.enabled && r.data.password && r.data.accounts?.length)
          setDemoQuick(r.data);
      })
      .catch(() => setDemoQuick(null));
  }, []);

  async function submitWithCredentials(loginEmail: string, loginPassword: string) {
    setLoading(true);
    try {
      const base = apiBase();
      const loginUrl = base ? `${base.replace(/\/$/, "")}/api/v1/auth/login` : "/api/v1/auth/login";
      const { data } = await axios.post<{ accessToken: string; refreshToken: string }>(loginUrl, {
        email: loginEmail,
        password: loginPassword,
      });
      setTokens(data.accessToken, data.refreshToken);
      notifications.show({ title: "Добро пожаловать", message: "С возвращением." });
      nav("/events");
      window.location.reload();
    } catch {
      notifications.show({ color: "red", title: "Ошибка входа", message: "Проверьте email и пароль." });
    } finally {
      setLoading(false);
    }
  }

  async function submit() {
    await submitWithCredentials(email, password);
  }

  return (
    <Stack maw={440} gap="md">
      <Title order={3}>Вход</Title>

      {demoQuick?.enabled && demoQuick.password && demoQuick.accounts && (
        <Menu shadow="md" width={400} closeOnItemClick>
          <Menu.Target>
            <Button variant="light" color="grape">
              Быстрый вход (демо)
            </Button>
          </Menu.Target>
          <Menu.Dropdown>
            <Menu.Label>Выберите пользователя — вход в один клик</Menu.Label>
            <ScrollArea.Autosize mah={340} type="auto" offsetScrollbars>
              {demoQuick.accounts.map((a) => (
                <Menu.Item
                  key={a.email}
                  onClick={() => void submitWithCredentials(a.email, demoQuick.password!)}
                  disabled={loading}
                >
                  <Group justify="space-between" wrap="nowrap" gap="xs">
                    <div style={{ minWidth: 0 }}>
                      <Text size="sm" fw={500} truncate>
                        {a.displayName}
                      </Text>
                      <Text size="xs" c="dimmed" truncate>
                        {a.email}
                      </Text>
                    </div>
                    <Badge size="xs" variant="outline" style={{ flexShrink: 0 }}>
                      {a.roleHint}
                    </Badge>
                  </Group>
                </Menu.Item>
              ))}
            </ScrollArea.Autosize>
          </Menu.Dropdown>
        </Menu>
      )}

      <TextInput label="Email" value={email} onChange={(e) => setEmail(e.currentTarget.value)} />
      <PasswordInput label="Пароль" value={password} onChange={(e) => setPassword(e.currentTarget.value)} />
      <Button loading={loading} onClick={() => void submit()}>
        Войти
      </Button>
      <Button variant="subtle" component={Link} to="/register">
        Регистрация
      </Button>
    </Stack>
  );
}
