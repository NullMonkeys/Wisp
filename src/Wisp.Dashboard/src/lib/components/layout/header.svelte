<script lang="ts">
	/* eslint-disable @typescript-eslint/no-unsafe-call */

	import Logo from '#lib/components/layout/logo.svelte';
	import ThemeSubmenu from '#lib/components/layout/theme-submenu.svelte';
	import ShortcutHint from '#lib/components/layout/shortcut-hint.svelte';
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';
	import * as Avatar from '#lib/components/ui/avatar/index.ts';

	import type { GetCurrentUserResponse } from '#lib/api/v1/types.gen.ts';
	import { loginUrl, logOut } from '#lib/auth.ts';
	import { keyshortcuts, shortcuts } from '#lib/shortcuts.ts';
	import { page } from '$app/state';
	import {
		IconChevronDown,
		IconLogout,
		IconLayoutDashboard,
		IconSettings
	} from '@tabler/icons-svelte';
	import { Button, buttonVariants } from '#lib/components/ui/button/index.ts';
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';

	let { user }: { user: GetCurrentUserResponse | undefined } = $props();

	const repo = 'https://github.com/NullMonkeys/Wisp';
	const links = [
		{ text: 'Docs', href: 'https://wisp.docs.nullmonkeys.com' },
		{ text: 'GitHub', href: repo }
	];

	let scrollY = $state(0);
	let scrolled = $derived(scrollY > 0);

	let displayName = $derived(user?.globalName ?? user?.username);
	let avatarUrl = $derived(user?.avatarUrl);
</script>

<svelte:window bind:scrollY />

<header
	class={[
		'sticky top-0 z-40 flex h-12 w-full items-center justify-center transition-colors duration-200',
		scrolled ? 'bg-background/80 backdrop-blur' : 'bg-transparent'
	]}
>
	<div class="mx-auto flex w-full max-w-250 items-center justify-between px-4">
		<div class="flex items-center gap-6">
			<a href={resolve('/(site)')} class="flex items-center gap-2 font-semibold">
				<Logo class="size-8" sizes="32px" />
				Wisp
			</a>
			<nav class="hidden items-center gap-4 text-sm text-muted-foreground sm:flex">
				{#each links as link (link.href)}
					<a href={link.href} rel="external" class="transition-colors hover:text-foreground">
						{link.text}
					</a>
				{/each}
			</nav>
		</div>

		{#if !user}
			<Button
				href={loginUrl(page.url.pathname + page.url.search)}
				variant="link"
				data-sveltekit-reload
			>
				Login
			</Button>
		{:else}
			<DropdownMenu.Root>
				<DropdownMenu.Trigger class="group {buttonVariants({ variant: 'link' })}">
					<div class="flex items-center gap-2">
						<Avatar.Root size="sm">
							<Avatar.Image src={avatarUrl} alt={displayName} />
							<Avatar.Fallback>{displayName?.[0]?.toUpperCase()}</Avatar.Fallback>
						</Avatar.Root>
						<span class="text-sm">{displayName}</span>
						<IconChevronDown
							class="size-4 text-muted-foreground transition-transform group-data-[state=open]:rotate-180"
						/>
					</div>
				</DropdownMenu.Trigger>
				<DropdownMenu.Content class="w-52">
					<DropdownMenu.Group>
						<DropdownMenu.Item onclick={() => void goto(resolve('/(site)/guilds'))}>
							<IconLayoutDashboard />
							Dashboard
							<ShortcutHint shortcut={shortcuts.dashboard} />
						</DropdownMenu.Item>
						<DropdownMenu.Item onclick={() => void goto(resolve('/(site)/settings'))}>
							<IconSettings />
							Settings
						</DropdownMenu.Item>
						<ThemeSubmenu />
					</DropdownMenu.Group>
					<DropdownMenu.Separator />
					<DropdownMenu.Group>
						<DropdownMenu.Item
							variant="destructive"
							aria-keyshortcuts={keyshortcuts(shortcuts.logOut)}
							onclick={() => logOut()}
						>
							<IconLogout />
							Log out
							<ShortcutHint shortcut={shortcuts.logOut} />
						</DropdownMenu.Item>
					</DropdownMenu.Group>
				</DropdownMenu.Content>
			</DropdownMenu.Root>
		{/if}
	</div>
	<div
		aria-hidden="true"
		class={[
			'pointer-events-none absolute inset-x-0 top-full h-[5px] transition-opacity duration-200 pixel-edge',
			scrolled ? 'opacity-100' : 'opacity-0'
		]}
	></div>
</header>
