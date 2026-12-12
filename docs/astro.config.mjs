// @ts-check
import starlight from "@astrojs/starlight";
import starlightThemeBlack from "starlight-theme-black";
import { defineConfig } from "astro/config";

const repo = "https://github.com/NullMonkeys/Wisp";

export default defineConfig({
  // served from GitHub Pages under this custom domain (see public/CNAME)
  site: "https://wisp.docs.nullmonkeys.com",
  integrations: [
    starlight({
      title: "Wisp",
      description: "A small, self-hosted Discord bot",
      logo: {
        light: "./src/assets/wisp-logo-light.webp",
        dark: "./src/assets/wisp-logo-dark.webp",
        alt: "",
      },
      favicon: "/favicon.svg",
      editLink: { baseUrl: `${repo}/edit/main/docs/` },
      lastUpdated: true,
      plugins: [
        starlightThemeBlack({
          docs: {
            showMarkdownActions: {
              agents: {
                chatgpt: true,
                claude: true,
                v0: true,
                scira: false,
              },
            },
          },
          navLinks: [
            { label: "Docs", link: "/guide/getting-started/" },
            { label: "Releases", link: `${repo}/releases` },
          ],
        }),
      ],
      social: [{ icon: "github", label: "GitHub", href: repo }],
      sidebar: [
        {
          label: "Guide",
          items: [
            { label: "Getting started", slug: "guide/getting-started" },
            { label: "Configuration", slug: "guide/configuration" },
            { label: "Running Wisp", slug: "guide/operations" },
          ],
        },
        {
          label: "Features",
          items: [
            { label: "Dashboard", slug: "features/dashboard" },
            { label: "Temp Voice", slug: "features/temp-voice" },
            { label: "Join Roles", slug: "features/join-roles" },
            { label: "Workflows", slug: "features/workflows" },
            { label: "API keys", slug: "features/api-keys" },
          ],
        },
        { label: "Development", slug: "development" },
      ],
    }),
  ],
});
