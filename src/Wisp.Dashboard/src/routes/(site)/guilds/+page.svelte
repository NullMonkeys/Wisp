<script lang="ts">
	import * as InputGroup from '#lib/components/ui/input-group/index.ts';

	import type { PageProps } from './$types';
	import type { UserGuildDto } from '#lib/api/v1/types.gen.ts';

	import { IconPlus, IconSearch } from '@tabler/icons-svelte';
	import { refreshAll } from '$app/navigation';
	import { inviteUrl } from '#lib/auth.ts';
	import { guildAcronym } from '#lib/discord.ts';
	import { resolve } from '$app/paths';

	let { data }: PageProps = $props();

	let query = $state('');
	const matches = (guild: UserGuildDto) =>
		guild.name.toLowerCase().includes(query.trim().toLowerCase());

	// the API caches the list for a while, so new servers or roles show up only after a refresh
	let guilds = $derived(data.guilds);

	let manageable = $derived(guilds.guilds.filter((g) => g.canManage));
	let added = $derived(manageable.filter((g) => g.botJoined && matches(g)));
	let notAdded = $derived(manageable.filter((g) => !g.botJoined && matches(g)));
	let hidden = $derived(guilds.total - manageable.length);

	let invited = false;
	function onfocus() {
		if (!invited) return;
		invited = false;
		void refreshAll();
	}
</script>

<svelte:window {onfocus} />

<svelte:head>
	<title>Servers | Wisp</title>
</svelte:head>

{#snippet icon(guild: UserGuildDto)}
	{#if guild.iconUrl}
		<img src={guild.iconUrl} alt="" loading="lazy" class="size-12 shrink-0 rounded-xl" />
	{:else}
		<span
			class="grid size-12 shrink-0 place-items-center rounded-xl bg-muted text-sm font-medium text-muted-foreground"
		>
			{guildAcronym(guild.name)}
		</span>
	{/if}
{/snippet}

<main class="mx-auto flex w-full max-w-250 flex-col gap-8 px-4 py-12">
	<div class="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
		<div class="flex flex-col gap-1">
			<h1 class="text-2xl font-semibold tracking-tight">Servers</h1>
			<p class="text-muted-foreground">Pick a server to set up Wisp in it.</p>
		</div>
		<div class="flex gap-2">
			{#if manageable.length > 8}
				<InputGroup.Root class="flex-1 sm:w-64">
					<InputGroup.Addon>
						<IconSearch />
					</InputGroup.Addon>
					<InputGroup.Input
						bind:value={query}
						placeholder="Search servers"
						aria-label="Search servers"
					/>
				</InputGroup.Root>
			{/if}
		</div>
	</div>

	{#if manageable.length === 0}
		<p class="max-w-prose text-muted-foreground">
			You don't own or administer any servers, so there's nothing to set up yet.
		</p>
	{:else if added.length === 0 && notAdded.length === 0}
		<p class="text-muted-foreground">No servers match "{query.trim()}".</p>
	{:else}
		{#if added.length > 0}
			<section class="flex flex-col gap-3" aria-labelledby="with-wisp">
				<h2 id="with-wisp" class="font-medium">With Wisp</h2>
				<ul class="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
					{#each added as guild (guild.id)}
						<li>
							<a
								href={resolve('/guilds/[id]', { id: guild.id })}
								class="flex items-center gap-3 rounded-lg bg-card p-3 ring-1 ring-foreground/10 transition-colors outline-none hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring"
							>
								{@render icon(guild)}
								<span class="truncate font-medium">{guild.name}</span>
							</a>
						</li>
					{/each}
				</ul>
			</section>
		{/if}

		{#if notAdded.length > 0}
			<section class="flex flex-col gap-3" aria-labelledby="without-wisp">
				<div class="flex flex-col gap-1">
					<h2 id="without-wisp" class="font-medium">Without Wisp</h2>
					<p class="text-sm text-muted-foreground">
						Add your bot to one of these, and it moves up once you're back.
					</p>
				</div>
				<ul class="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
					{#each notAdded as guild (guild.id)}
						<li>
							<a
								href={inviteUrl(guild.id)}
								target="_blank"
								rel="external noopener"
								onclick={() => (invited = true)}
								class="group flex items-center gap-3 rounded-lg border border-dashed p-3 transition-colors outline-none hover:border-solid hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring"
							>
								<span
									class="shrink-0 opacity-60 grayscale transition group-hover:opacity-100 group-hover:grayscale-0"
								>
									{@render icon(guild)}
								</span>
								<span class="flex-1 truncate text-muted-foreground group-hover:text-foreground">
									{guild.name}
								</span>
								<span
									class="flex shrink-0 items-center gap-1 text-sm text-muted-foreground group-hover:text-foreground"
								>
									<IconPlus class="size-4" />
									Add
								</span>
							</a>
						</li>
					{/each}
				</ul>
			</section>
		{/if}
	{/if}

	{#if hidden > 0}
		<p class="text-sm text-muted-foreground">
			{hidden === 1
				? "1 server is hidden because you don't own or administer it"
				: `${hidden} servers are hidden because you don't own or administer them`}
		</p>
	{/if}
</main>
