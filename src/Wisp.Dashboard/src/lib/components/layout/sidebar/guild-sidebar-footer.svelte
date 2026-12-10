<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';
	import * as Avatar from '#lib/components/ui/avatar/index.ts';

	import ThemeSubmenu from '#lib/components/layout/theme-submenu.svelte';

	import type { GetCurrentUserResponse } from '#lib/api/v1/types.gen.ts';

	import { IconHome, IconLogout, IconSelector } from '@tabler/icons-svelte';
	import { resolve } from '$app/paths';
	import { logOut } from '#lib/auth.ts';

	let { user }: { user: GetCurrentUserResponse } = $props();

	const sidebar = Sidebar.useSidebar();
	let collapsed = $derived(sidebar.state === 'collapsed' && !sidebar.isMobile);

	let displayName = $derived(user.globalName ?? user.username);
</script>

{#snippet userInfo()}
	<Avatar.Root>
		<Avatar.Image src={user.avatarUrl} alt="" />
		<Avatar.Fallback>{displayName[0]?.toUpperCase()}</Avatar.Fallback>
	</Avatar.Root>
	<span class="flex min-w-0 flex-1 flex-col text-left leading-tight">
		<span class="truncate text-sm font-medium">{displayName}</span>
		<span class="truncate text-xs text-muted-foreground">@{user.username}</span>
	</span>
{/snippet}

<Sidebar.Footer>
	<Sidebar.Menu>
		<Sidebar.MenuItem>
			<DropdownMenu.Root>
				<DropdownMenu.Trigger>
					{#snippet child({ props })}
						<Sidebar.MenuButton {...props} size="lg">
							{@render userInfo()}
							<IconSelector class="ml-auto text-muted-foreground" />
						</Sidebar.MenuButton>
					{/snippet}
				</DropdownMenu.Trigger>
				<DropdownMenu.Content
					class="w-(--bits-dropdown-menu-anchor-width) min-w-56"
					side={collapsed ? 'right' : 'top'}
					align={collapsed ? 'end' : 'center'}
				>
					<DropdownMenu.Label class="flex items-center gap-2 p-1.5 font-normal text-foreground">
						{@render userInfo()}
					</DropdownMenu.Label>
					<DropdownMenu.Separator />
					<DropdownMenu.Group>
						<DropdownMenu.Item>
							{#snippet child({ props })}
								<a href={resolve('/(site)')} {...props}>
									<IconHome />
									Home
								</a>
							{/snippet}
						</DropdownMenu.Item>
						<ThemeSubmenu />
					</DropdownMenu.Group>
					<DropdownMenu.Separator />
					<DropdownMenu.Item variant="destructive" onclick={() => logOut()}>
						<IconLogout />
						Log out
					</DropdownMenu.Item>
				</DropdownMenu.Content>
			</DropdownMenu.Root>
		</Sidebar.MenuItem>
	</Sidebar.Menu>
</Sidebar.Footer>
