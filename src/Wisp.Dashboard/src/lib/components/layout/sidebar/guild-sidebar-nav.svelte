<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';

	import {
		IconComponents,
		IconLayoutDashboard,
		IconRoute,
		IconUserPlus,
		IconVolume
	} from '@tabler/icons-svelte';
	import { resolve } from '$app/paths';
	import { page } from '$app/state';

	let { guildId }: { guildId: string } = $props();

	type NavItem = {
		label: string;
		icon: typeof IconVolume;
		route:
			| '/guilds/[id]'
			| '/guilds/[id]/temp-voice'
			| '/guilds/[id]/join-roles'
			| '/guilds/[id]/workflows'
			| '/guilds/[id]/component-builder';
	};

	const overview: NavItem = {
		label: 'Overview',
		icon: IconLayoutDashboard,
		route: '/guilds/[id]'
	};

	const features: NavItem[] = [
		{ label: 'Temp Voice', icon: IconVolume, route: '/guilds/[id]/temp-voice' },
		{ label: 'Join Roles', icon: IconUserPlus, route: '/guilds/[id]/join-roles' },
		{ label: 'Workflows', icon: IconRoute, route: '/guilds/[id]/workflows' },
		{
			label: 'Component Builder',
			icon: IconComponents,
			route: '/guilds/[id]/component-builder'
		}
	];

	// a feature's sub-pages keep its button highlighted; Overview only matches itself
	const isActive = (item: NavItem) =>
		item === overview
			? page.route.id === item.route
			: page.route.id?.startsWith(item.route) === true;
</script>

{#snippet link(item: NavItem)}
	<Sidebar.MenuItem>
		{#if isActive(item)}
			<span
				aria-hidden="true"
				class="absolute top-1/2 -left-2 h-[11px] w-[3px] -translate-y-1/2 bg-[repeating-linear-gradient(to_bottom,var(--sidebar-foreground)_0_3px,transparent_3px_4px)] group-data-[collapsible=icon]:hidden"
			></span>
		{/if}
		<Sidebar.MenuButton isActive={isActive(item)} tooltipContent={item.label}>
			{#snippet child({ props })}
				<a href={resolve(item.route, { id: guildId })} {...props}>
					<item.icon />
					<span>{item.label}</span>
				</a>
			{/snippet}
		</Sidebar.MenuButton>
	</Sidebar.MenuItem>
{/snippet}

<Sidebar.Group>
	<Sidebar.Menu>
		{@render link(overview)}
	</Sidebar.Menu>
</Sidebar.Group>

<Sidebar.Group>
	<Sidebar.GroupLabel>Features</Sidebar.GroupLabel>
	<Sidebar.Menu>
		{#each features as item (item.route)}
			{@render link(item)}
		{/each}
	</Sidebar.Menu>
</Sidebar.Group>
