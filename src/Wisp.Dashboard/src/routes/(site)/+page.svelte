<script lang="ts">
	import BotProfileDemo from '#lib/components/landing/bot-profile-demo.svelte';
	import DashboardDemo from '#lib/components/landing/dashboard-demo.svelte';

	import type { PageProps } from './$types';

	import { Button } from '#lib/components/ui/button/index.ts';
	import {
		IconBrandDiscordFilled,
		IconBrandGithub,
		IconLayoutDashboard
	} from '@tabler/icons-svelte';
	import { loginUrl } from '#lib/auth.ts';

	let { data }: PageProps = $props();

	const repo = 'https://github.com/NullMonkeys/Wisp';
</script>

<svelte:head>
	<title>Wisp</title>
	<meta name="description" content="A small, self-hosted Discord bot" />
</svelte:head>

<main class="mx-auto w-full max-w-250 px-4">
	<section
		class="grid items-center gap-12 pt-16 pb-12 sm:pt-24 md:grid-cols-[minmax(0,1fr)_auto] md:gap-16"
	>
		<div class="flex max-w-xl flex-col gap-3">
			<h1 class="text-4xl font-semibold tracking-tight text-balance sm:text-5xl">
				A small, <span class="whitespace-nowrap">self-hosted</span> Discord bot
			</h1>
			<p class="text-lg text-pretty text-muted-foreground">
				Wisp runs on your own hardware, under your bot's name and avatar. Turn on only what your
				server needs.
			</p>
			<div class="mt-2 flex flex-wrap gap-2">
				{#if data.user}
					<Button href="/guilds" size="lg">
						<IconLayoutDashboard />
						Dashboard
					</Button>
				{:else}
					<Button href={loginUrl()} size="lg" data-sveltekit-reload>
						<IconBrandDiscordFilled />
						Login
					</Button>
				{/if}
				<Button href={repo} target="_blank" rel="external noopener" size="lg" variant="outline">
					<IconBrandGithub />
					GitHub
				</Button>
			</div>
		</div>

		<BotProfileDemo />
	</section>

	<section class="flex flex-col gap-10 border-t py-12">
		<div class="flex max-w-xl flex-col gap-3">
			<h2 class="text-2xl font-semibold tracking-tight text-balance">Run it from the dashboard</h2>
			<p class="text-pretty text-muted-foreground">
				Log in with Discord, pick a server and turn features on with a switch. Wisp applies each
				change in Discord straight away, and you can see what's going on from your browser.
			</p>
		</div>

		<DashboardDemo />
	</section>
</main>
