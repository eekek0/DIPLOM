import { createTheme, MantineColorsTuple } from "@mantine/core";

const blue: MantineColorsTuple = [
  "#E7F5FF",
  "#D0EBFF",
  "#A5D8FF",
  "#74C0FC",
  "#4DABF7",
  "#228BE6",
  "#1C7ED6",
  "#1971C2",
  "#1864AB",
  "#184E77"
];

export const appTheme = createTheme({
  primaryColor: "blue",
  colors: { blue },
  defaultRadius: "md",
  fontFamily: "system-ui, -apple-system, Segoe UI, sans-serif",
  other: {
    shellBg: "#F0F9FF",
    navBg: "#FFFFFF",
    cardBg: "#FFFFFF",
    sectionBg: "#E7F5FF",
    border: "#D0EBFF",
    text: "#212529",
    muted: "#868E96"
  }
});
