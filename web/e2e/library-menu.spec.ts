import { expect, test } from "@playwright/test";
import { registerUserByApi, signInWithToken, uploadFakeVideo } from "./helpers";

test("owner can change visibility and delete from the video card menu", async ({ page, request }) => {
  const suffix = `${Date.now()}-menu`;
  const title = `Playwright Menu ${suffix}`;

  const { token } = await registerUserByApi(request, suffix);
  await signInWithToken(page, token);
  await uploadFakeVideo(page, title, "Public");

  await page.goto("/my-videos");
  await expect(page.getByText(title)).toBeVisible({ timeout: 15000 });

  const menuButton = page.getByRole("button", { name: `Actions for ${title}` });
  await menuButton.click();
  await page.getByRole("menuitemradio", { name: "Unlisted" }).click();

  await menuButton.click();
  await expect(page.getByRole("menuitemradio", { name: "Unlisted" })).toHaveAttribute("aria-checked", "true");

  page.once("dialog", (dialog) => dialog.accept());
  await page.getByRole("menuitem", { name: "Delete" }).click();
  await expect(page.getByText(title)).toHaveCount(0);
});
