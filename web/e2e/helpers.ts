import { APIRequestContext, expect, Page } from "@playwright/test";

export async function registerUser(page: Page, suffix = Date.now().toString()) {
  const safeSuffix = suffix.replace(/[^a-zA-Z0-9_]/g, "_");
  const username = `pw${safeSuffix}`.slice(0, 32);
  const displayName = `Playwright ${suffix}`;
  const password = "playwright-pass-123";

  await page.goto("/login");
  await page.getByRole("tab", { name: "Create account" }).click();
  await page.getByLabel("Username").fill(username);
  await page.getByLabel("Display name").fill(displayName);
  await page.getByLabel("Password", { exact: true }).fill(password);
  await page.getByLabel("Confirm password").fill(password);
  await page.getByRole("button", { name: "Create account" }).click();

  await page.waitForURL("**/");
  await expect(page).toHaveURL(/\/$/);

  return { username, displayName, password };
}

export async function registerUserByApi(request: APIRequestContext, suffix = Date.now().toString()) {
  const safeSuffix = suffix.replace(/[^a-zA-Z0-9_]/g, "_");
  const username = `pw${safeSuffix}`.slice(0, 32);
  const displayName = `Playwright ${suffix}`;
  const password = "playwright-pass-123";
  const apiBaseUrl = process.env.PLAYWRIGHT_API_BASE_URL ?? "http://localhost:8080";

  const response = await request.post(`${apiBaseUrl}/api/auth/register`, {
    data: { username, displayName, password },
  });
  expect(response.ok()).toBeTruthy();

  const data = (await response.json()) as { accessToken: string };
  return { username, displayName, password, token: data.accessToken };
}

export async function signInWithToken(page: Page, token: string) {
  await page.goto("/");
  await page.evaluate((value) => localStorage.setItem("ytc_access_token", value), token);
  await page.reload();
}

export async function uploadFakeVideo(page: Page, title: string, visibility: "Public" | "Unlisted" | "Private" = "Public") {
  await page.goto("/upload");
  await page.getByLabel("Title").fill(title);
  await page.getByLabel("Description").fill("Uploaded by Playwright.");
  await page.getByLabel("Visibility").selectOption(visibility);
  await page.getByLabel("Video file").setInputFiles({
    name: "playwright-upload.mp4",
    mimeType: "video/mp4",
    buffer: Buffer.from("fake mp4 bytes for upload flow"),
  });

  await page.getByRole("button", { name: "Upload" }).click();
  await expect(page.getByText("Queued for processing")).toBeVisible({ timeout: 15000 });
  await expect(page.getByRole("link", { name: "My videos" })).toBeVisible();
}
