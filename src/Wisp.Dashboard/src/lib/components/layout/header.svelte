<script lang="ts">
	/* eslint-disable @typescript-eslint/no-unsafe-call */

	import Logo from '#lib/components/layout/logo.svelte';
	import ThemeSubmenu from '#lib/components/layout/theme-submenu.svelte';
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';
	import * as Avatar from '#lib/components/ui/avatar/index.ts';

	import type { GetCurrentUserResponse } from '#lib/api/v1/types.gen.ts';
	import { loginUrl, logOut } from '#lib/auth.ts';
	import { page } from '$app/state';
	import {
		IconBrandDiscordFilled,
		IconChevronDown,
		IconLogout,
		IconLayoutDashboard
	} from '@tabler/icons-svelte';
	import { Button, buttonVariants } from '#lib/components/ui/button/index.ts';
	import { resolve } from '$app/paths';
	import { goto } from '$app/navigation';

	let { user }: { user: GetCurrentUserResponse | undefined } = $props();

	let displayName = $derived(user?.globalName ?? user?.username);
	let avatarUrl = $derived(user?.avatarUrl);
</script>

<header
	class="sticky top-0 z-40 flex h-12 w-full items-center justify-center border-b bg-background/80 backdrop-blur"
>
	<div class="mx-auto flex w-full max-w-250 items-center justify-between px-4">
		<a href={resolve('/(site)')} class="flex items-center gap-2 font-semibold">
			<Logo class="size-8" sizes="32px" />
			Wisp
		</a>

		{#if !user}
			<Button href={loginUrl(page.url.pathname + page.url.search)} data-sveltekit-reload>
				<IconBrandDiscordFilled />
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
				<DropdownMenu.Content class="w-44">
					<DropdownMenu.Group>
						<DropdownMenu.Item onclick={() => void goto(resolve('/(site)/guilds'))}>
							<IconLayoutDashboard />
							Dashboard
						</DropdownMenu.Item>
						<ThemeSubmenu />
					</DropdownMenu.Group>
					<DropdownMenu.Separator />
					<DropdownMenu.Group>
						<DropdownMenu.Item variant="destructive" onclick={() => logOut()}>
							<IconLogout />
							Log Out
						</DropdownMenu.Item>
					</DropdownMenu.Group>
				</DropdownMenu.Content>
			</DropdownMenu.Root>
		{/if}
	</div>
</header>
