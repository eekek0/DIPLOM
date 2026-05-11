import { render, screen } from "@testing-library/react";
import { MantineProvider } from "@mantine/core";
import { BrowserRouter } from "react-router-dom";
import { describe, expect, it } from "vitest";
import { LoginPage } from "./LoginPage";

describe("LoginPage", () => {
  it("renders email field", () => {
    render(
      <MantineProvider>
        <BrowserRouter>
          <LoginPage />
        </BrowserRouter>
      </MantineProvider>
    );
    expect(screen.getByLabelText(/Email/i)).toBeInTheDocument();
  });
});
