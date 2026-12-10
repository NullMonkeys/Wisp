<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';

	import GuildIcon from './guild-icon.svelte';

	import type { GetGuildResponse, UserGuildDto } from '#lib/api/v1/types.gen.ts';

	import { IconCheck, IconLayoutGrid, IconSelector } from '@tabler/icons-svelte';
	import { resolve } from '$app/paths';

	let { guild, guilds }: { guild: GetGuildResponse; guilds: UserGuildDto[] } = $props();

	const sidebar = Sidebar.useSidebar();
	let collapsed = $derived(sidebar.state === 'collapsed' && !sidebar.isMobile);
</script>

<Sidebar.Header>
	<Sidebar.Menu>
		<Sidebar.MenuItem>
			<DropdownMenu.Root>
				<DropdownMenu.Trigger>
					{#snippet child({ props })}
						<Sidebar.MenuButton {...props} size="lg">
							<GuildIcon {guild} />
							<span class="flex-1 truncate text-sm font-medium">{guild.name}</span>
							<IconSelector class="ml-auto text-muted-foreground" />
						</Sidebar.MenuButton>
					{/snippet}
				</DropdownMenu.Trigger>
				<DropdownMenu.Content
					class="w-(--bits-dropdown-menu-anchor-width) min-w-56"
					side={collapsed ? 'right' : 'bottom'}
					align={collapsed ? 'start' : 'center'}
				>
					<DropdownMenu.Group>
						<DropdownMenu.Label>Servers</DropdownMenu.Label>
						{#each guilds as g (g.id)}
							{@const current = g.id === guild.id}
							<DropdownMenu.Item aria-current={current ? 'page' : undefined}>
								{#snippet child({ props })}
									<a href={resolve('/guilds/[id]', { id: g.id })} {...props}>
										<GuildIcon guild={g} size="sm" />
										<span class="flex-1 truncate">{g.name}</span>
										{#if current}
											<IconCheck class="size-4" />
										{/if}
									</a>
								{/snippet}
							</DropdownMenu.Item>
						{/each}
					</DropdownMenu.Group>
					<DropdownMenu.Separator />
					<DropdownMenu.Item>
						{#snippet child({ props })}
							<a href={resolve('/(site)/guilds')} {...props}>
								<IconLayoutGrid class="size-4" />
								All servers
							</a>
						{/snippet}
					</DropdownMenu.Item>
				</DropdownMenu.Content>
			</DropdownMenu.Root>
		</Sidebar.MenuItem>
	</Sidebar.Menu>
</Sidebar.Header>
