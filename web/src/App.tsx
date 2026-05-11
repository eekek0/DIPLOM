import type { ReactNode } from "react";
import { AppShell, Burger, Group, NavLink, Text } from "@mantine/core";
import { useDisclosure } from "@mantine/hooks";
import { Navigate, Route, Routes, useLocation, useNavigate } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import { api, getAccessToken } from "./api/client";
import { EventsPage } from "./pages/EventsPage";
import { EventDetailPage } from "./pages/EventDetailPage";
import { AlbumsPage } from "./pages/AlbumsPage";
import { AlbumDetailPage } from "./pages/AlbumDetailPage";
import { NewsPage } from "./pages/NewsPage";
import { DonationsPage } from "./pages/DonationsPage";
import { VolunteersPage } from "./pages/VolunteersPage";
import { LoginPage } from "./pages/LoginPage";
import { RegisterPage } from "./pages/RegisterPage";
import { MePage } from "./pages/MePage";
import { LeaderEventsPage } from "./pages/leader/LeaderEventsPage";
import { OfficeReportsPage } from "./pages/office/OfficeReportsPage";
import { AdminUsersPage } from "./pages/admin/AdminUsersPage";

type Me = {
  id: string;
  email: string;
  roles: string[];
  userType: string;
};

function useMe() {
  return useQuery({
    queryKey: ["me"],
    enabled: !!getAccessToken(),
    queryFn: async () => {
      const { data } = await api.get<Me>("/api/v1/me");
      return data;
    },
    retry: false
  });
}

function Shell({ children }: { children: ReactNode }) {
  const [opened, { toggle }] = useDisclosure();
  const nav = useNavigate();
  const loc = useLocation();
  const me = useMe();

  const links = [
    { to: "/events", label: "Мероприятия" },
    { to: "/albums", label: "Альбомы" },
    { to: "/news", label: "Новости" },
    { to: "/donations", label: "Пожертвования" },
    { to: "/volunteers", label: "Наши волонтёры" }
  ];

  const leader = me.data?.roles.includes("VolunteerLeader");
  const academic = me.data?.roles.includes("AcademicStaff");
  const admin = me.data?.roles.includes("Administrator");

  return (
    <AppShell
      header={{ height: 56 }}
      navbar={{
        width: 260,
        breakpoint: "sm",
        collapsed: { mobile: !opened }
      }}
      padding="md"
      styles={{
        main: { background: "#F0F9FF" }
      }}
    >
      <AppShell.Header>
        <Group h="100%" px="md" justify="space-between">
          <Group>
            <Burger opened={opened} onClick={toggle} hiddenFrom="sm" size="sm" />
            <Text fw={700} c="blue.7">
              Волонтёрский портал
            </Text>
          </Group>
          <Group gap="xs">
            {me.isSuccess ? (
              <>
                {(leader || academic || admin) && (
                  <Text size="sm" c="dimmed">
                    {me.data?.email}
                  </Text>
                )}
                <NavLink
                  label="Профиль"
                  onClick={() => nav("/me")}
                  style={{ width: "auto", fontWeight: 500 }}
                />
                <NavLink
                  label="Выход"
                  onClick={() => {
                    localStorage.clear();
                    nav("/login");
                    window.location.reload();
                  }}
                  style={{ width: "auto" }}
                />
              </>
            ) : (
              <NavLink label="Вход" onClick={() => nav("/login")} style={{ width: "auto" }} />
            )}
          </Group>
        </Group>
      </AppShell.Header>
      <AppShell.Navbar p="md">
        {links.map((l) => (
          <NavLink
            key={l.to}
            label={l.label}
            active={loc.pathname.startsWith(l.to)}
            onClick={() => {
              nav(l.to);
              toggle();
            }}
          />
        ))}
        {leader && (
          <NavLink
            label="Кабинет руководителя"
            active={loc.pathname.startsWith("/leader")}
            onClick={() => nav("/leader/events")}
          />
        )}
        {academic && (
          <NavLink
            label="Деканат: отчёты"
            active={loc.pathname.startsWith("/office")}
            onClick={() => nav("/office/reports")}
          />
        )}
        {admin && (
          <NavLink
            label="Администрирование"
            active={loc.pathname.startsWith("/admin")}
            onClick={() => nav("/admin/users")}
          />
        )}
      </AppShell.Navbar>
      <AppShell.Main>{children}</AppShell.Main>
    </AppShell>
  );
}

export default function App() {
  return (
    <Shell>
      <Routes>
        <Route path="/" element={<Navigate to="/events" replace />} />
        <Route path="/events" element={<EventsPage />} />
        <Route path="/events/:id" element={<EventDetailPage />} />
        <Route path="/albums" element={<AlbumsPage />} />
        <Route path="/albums/:id" element={<AlbumDetailPage />} />
        <Route path="/news" element={<NewsPage />} />
        <Route path="/donations" element={<DonationsPage />} />
        <Route path="/volunteers" element={<VolunteersPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/me" element={<MePage />} />
        <Route path="/leader/events" element={<LeaderEventsPage />} />
        <Route path="/office/reports" element={<OfficeReportsPage />} />
        <Route path="/admin/users" element={<AdminUsersPage />} />
        <Route path="*" element={<Text p="md">Страница не найдена</Text>} />
      </Routes>
    </Shell>
  );
}
