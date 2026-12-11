<script lang="ts">
	import * as Sidebar from '#lib/components/ui/sidebar/index.ts';

	import GuildSidebar from '#lib/components/layout/sidebar/guild-sidebar.svelte';
	import GuildIcon from '#lib/components/layout/sidebar/guild-icon.svelte';
	import PixelField from '#lib/components/layout/pixel-field.svelte';

	import type { LayoutProps } from './$types';

	import { page } from '$app/state';
	import { resolve } from '$app/paths';

	let { children, data, params }: LayoutProps = $props();

	const sections: Record<string, string> = {
		'/guilds/[id]/temp-voice': 'Temp Voice',
		'/guilds/[id]/join-roles': 'Join Roles',
		'/guilds/[id]/component-builder': 'Component Builder',
		'/guilds/[id]/logs': 'Logs'
	};

	let scrollY = $state(0);
	let scrolled = $derived(scrollY > 0);

	let section = $derived(
		Object.entries(sections).find(([route]) => page.route.id?.startsWith(route))?.[1]
	);
</script>

<svelte:window bind:scrollY />

<Sidebar.Provider>
	<GuildSidebar user={data.user} guild={data.guild} guilds={data.guilds} />
	<Sidebar.Inset class="isolate">
		<PixelField
			interactive={false}
			drift
			class="absolute inset-x-0 top-0 -z-10 h-52 overflow-hidden mask-b-from-30% mask-b-to-100% md:rounded-t-xl"
		/>
		<header
			class={[
				'sticky top-0 z-10 flex h-12 shrink-0 items-center gap-2 px-2 transition-colors duration-200 md:rounded-t-xl',
				scrolled ? 'bg-background/80 backdrop-blur' : 'bg-transparent'
			]}
		>
			<Sidebar.Trigger size="icon-lg" />
			<nav aria-label="Breadcrumb" class="min-w-0">
				<ol class="flex min-w-0 items-center gap-1.5 text-sm">
					<li class="flex min-w-0 items-center">
						{#if section}
							<a
								href={resolve('/guilds/[id]', { id: params.id })}
								class="flex min-w-0 items-center gap-2 rounded-md text-muted-foreground transition-colors outline-none hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring"
							>
								<GuildIcon guild={data.guild} size="sm" />
								<span class="truncate">{data.guild.name}</span>
							</a>
						{:else}
							<span class="flex min-w-0 items-center gap-2" aria-current="page">
								<GuildIcon guild={data.guild} size="sm" />
								<span class="truncate font-medium">{data.guild.name}</span>
							</span>
						{/if}
					</li>
					{#if section}
						<li aria-hidden="true" class="text-muted-foreground/60">/</li>
						<li class="truncate font-medium" aria-current="page">{section}</li>
					{/if}
				</ol>
			</nav>
			<div
				aria-hidden="true"
				class={[
					'pointer-events-none absolute inset-x-0 top-full h-[5px] transition-opacity duration-200 pixel-edge',
					scrolled ? 'opacity-100' : 'opacity-0'
				]}
			></div>
		</header>
		<div class="flex flex-1 flex-col">
			{@render children?.()}
		</div>
	</Sidebar.Inset>
</Sidebar.Provider>
