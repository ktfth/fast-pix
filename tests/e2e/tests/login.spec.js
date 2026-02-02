const { test, expect } = require("@playwright/test");

test("login flow redirects to dashboard", async ({ page }) => {
  const clientId = process.env.E2E_CLIENT_ID || "dev-client";
  const clientSecret = process.env.E2E_CLIENT_SECRET || "dev-client-secret";

  await page.goto("/");

  await expect(page).toHaveURL(/\/login/i);
  await expect(page.getByText("FastPix Admin")).toBeVisible();

  const clientIdInput = page.locator('input[placeholder="Digite seu Client ID"]').first();
  const clientSecretInput = page.locator('input[placeholder="Digite seu Client Secret"]').first();

  await clientIdInput.click();
  await page.keyboard.type(clientId);
  await clientIdInput.press("Tab");
  await expect(clientIdInput).toHaveValue(clientId);

  await clientSecretInput.click();
  await page.keyboard.type(clientSecret);
  await clientSecretInput.press("Tab");
  await expect(clientSecretInput).toHaveValue(clientSecret);

  await page.getByRole("button", { name: "Entrar" }).click();

  let request = null;
  try {
    request = await page.waitForRequest(
      (req) => req.url().includes("/auth/token") && req.method() === "POST",
      { timeout: 3000 }
    );
  } catch {
    const clientIdValue = await clientIdInput.inputValue();
    const clientSecretValue = await clientSecretInput.inputValue();
    test.info().attach("login-input-values", {
      body: JSON.stringify({ clientIdValue, clientSecretValue }, null, 2),
      contentType: "application/json",
    });
    throw new Error("Login submit did not trigger /auth/token request.");
  }

  const postData = request.postData() || "";
  test.info().attach("auth-token-request", {
    body: postData,
    contentType: "application/json",
  });

  if (postData) {
    const parsed = JSON.parse(postData);
    expect(parsed.clientId).toBe(clientId);
    expect(parsed.clientSecret).toBe(clientSecret);
  }

  await expect(page).toHaveURL(/\/$/);
  await expect(page.getByText("Dashboard")).toBeVisible();
});
