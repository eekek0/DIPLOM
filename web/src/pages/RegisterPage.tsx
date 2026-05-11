import { Button, PasswordInput, SegmentedControl, Stack, TextInput, Title } from "@mantine/core";
import { notifications } from "@mantine/notifications";
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import axios from "axios";
import { setTokens } from "../api/client";

export function RegisterPage() {
  const nav = useNavigate();
  const [mode, setMode] = useState<"student" | "employee">("student");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [studentBook, setStudentBook] = useState("");
  const [group, setGroup] = useState("");
  const [phone, setPhone] = useState("");
  const [position, setPosition] = useState("");
  const [loading, setLoading] = useState(false);

  async function submit() {
    setLoading(true);
    try {
      const base = import.meta.env.VITE_API_URL?.trim() || "";
      const path = mode === "student" ? "/api/v1/auth/register/student" : "/api/v1/auth/register/employee";
      const url = base ? `${base.replace(/\/$/, "")}${path}` : path;
      const body =
        mode === "student"
          ? { email, password, firstName, lastName, patronymic: null, studentBookNumber: studentBook, groupName: group || null }
          : { email, password, firstName, lastName, patronymic: null, phone: phone || null, position: position || null };
      const { data } = await axios.post<{ accessToken: string; refreshToken: string }>(url, body);
      setTokens(data.accessToken, data.refreshToken);
      notifications.show({ title: "Регистрация успешна", message: "Профиль создан." });
      nav("/me");
      window.location.reload();
    } catch {
      notifications.show({ color: "red", title: "Ошибка регистрации", message: "Проверьте данные и попробуйте снова." });
    } finally {
      setLoading(false);
    }
  }

  return (
    <Stack maw={440}>
      <Title order={3}>Регистрация</Title>
      <SegmentedControl value={mode} onChange={(v) => setMode(v as "student" | "employee")} data={[{ label: "Студент", value: "student" }, { label: "Сотрудник", value: "employee" }]} />
      <TextInput label="Email" value={email} onChange={(e) => setEmail(e.currentTarget.value)} />
      <PasswordInput label="Пароль (мин. 8 символов, цифра)" value={password} onChange={(e) => setPassword(e.currentTarget.value)} />
      <TextInput label="Имя" value={firstName} onChange={(e) => setFirstName(e.currentTarget.value)} />
      <TextInput label="Фамилия" value={lastName} onChange={(e) => setLastName(e.currentTarget.value)} />
      {mode === "student" ? (
        <>
          <TextInput label="Зачётка (5 цифр)" value={studentBook} onChange={(e) => setStudentBook(e.currentTarget.value)} maxLength={5} />
          <TextInput label="Группа" value={group} onChange={(e) => setGroup(e.currentTarget.value)} />
        </>
      ) : (
        <>
          <TextInput label="Телефон" value={phone} onChange={(e) => setPhone(e.currentTarget.value)} />
          <TextInput label="Должность" value={position} onChange={(e) => setPosition(e.currentTarget.value)} />
        </>
      )}
      <Button loading={loading} onClick={submit}>
        Зарегистрироваться
      </Button>
      <Button variant="subtle" component={Link} to="/login">
        Уже есть аккаунт
      </Button>
    </Stack>
  );
}
