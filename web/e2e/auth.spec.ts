import { expect, test } from "@playwright/test";
import { registerUser } from "./helpers";

test("user can create an account from the login page", async ({ page }) => {
  const { displayName } = await registerUser(page);

  await expect(page.getByLabel(`Account menu for ${displayName}`)).toBeVisible();
  await expect(page.getByRole("link", { name: "Sign in" })).toHaveCount(0);
});
