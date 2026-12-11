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
		<img
			src={guild.iconUrl}
			alt=""
			loading="lazy"
			class="size-14 rounded-[1.25rem] transition-[border-radius] duration-200 group-hover:rounded-xl"
		/>
	{:else}
		<span
			class="grid size-14 place-items-center rounded-[1.25rem] bg-muted text-sm font-medium text-muted-foreground ring-1 ring-foreground/10 transition-[border-radius] duration-200 ring-inset group-hover:rounded-xl"
		>
			{guildAcronym(guild.name)}
		</span>
	{/if}
{/snippet}

{#snippet heading(id: string, text: string, note?: string)}
	<div class="flex flex-wrap items-baseline gap-x-2 gap-y-0.5">
		<h2 {id} class="text-xs font-medium">{text}</h2>
		{#if note}<p class="text-xs text-muted-foreground">{note}</p>{/if}
	</div>
{/snippet}

<main class="mx-auto flex w-full max-w-250 flex-col gap-6 px-4 py-10">
	<div class="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
		<div class="flex flex-col gap-0.5">
			<h1 class="text-base font-semibold">Servers</h1>
			<p class="text-xs text-muted-foreground">Pick a server to set up Wisp in it.</p>
		</div>
		{#if manageable.length > 8}
			<InputGroup.Root class="sm:w-56">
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

	{#if manageable.length === 0}
		<p class="text-muted-foreground">
			You don't own or administer any servers, so there's nothing to set up yet.
		</p>
	{:else if added.length === 0 && notAdded.length === 0}
		<p class="text-muted-foreground">No servers match "{query.trim()}".</p>
	{:else}
		{#if added.length > 0}
			<section class="flex flex-col gap-2" aria-labelledby="with-wisp">
				{@render heading('with-wisp', 'With Wisp')}
				<ul class="-mx-2 grid grid-cols-[repeat(auto-fill,minmax(6.5rem,1fr))]">
					{#each added as guild (guild.id)}
						<li>
							<a
								href={resolve('/guilds/[id]', { id: guild.id })}
								class="group flex flex-col items-center gap-2 rounded-lg px-2 pt-3 pb-2.5 text-center transition-colors outline-none hover:bg-muted/60 focus-visible:bg-muted/60 focus-visible:ring-2 focus-visible:ring-ring"
							>
								{@render icon(guild)}
								<span class="line-clamp-2 w-full text-xs font-medium break-words">
									{guild.name}
								</span>
							</a>
						</li>
					{/each}
				</ul>
			</section>
		{/if}

		{#if notAdded.length > 0}
			<section class="flex flex-col gap-2" aria-labelledby="without-wisp">
				{@render heading(
					'without-wisp',
					'Without Wisp',
					"Add your bot to one of these, and it moves up once you're back."
				)}
				<ul class="-mx-2 grid grid-cols-[repeat(auto-fill,minmax(6.5rem,1fr))]">
					{#each notAdded as guild (guild.id)}
						<li>
							<a
								href={inviteUrl(guild.id)}
								target="_blank"
								rel="external noopener"
								onclick={() => (invited = true)}
								class="group flex flex-col items-center gap-2 rounded-lg px-2 pt-3 pb-2.5 text-center transition-colors outline-none hover:bg-muted/60 focus-visible:bg-muted/60 focus-visible:ring-2 focus-visible:ring-ring"
							>
								<span class="relative">
									<span
										class="block opacity-50 grayscale transition group-hover:opacity-100 group-hover:grayscale-0"
									>
										{@render icon(guild)}
									</span>
									<span
										class="absolute -right-1 -bottom-1 grid size-5 place-items-center rounded-full bg-background text-muted-foreground ring-1 ring-border transition-colors group-hover:bg-primary group-hover:text-primary-foreground group-hover:ring-primary"
									>
										<IconPlus class="size-3" />
									</span>
								</span>
								<span
									class="line-clamp-2 w-full text-xs break-words text-muted-foreground group-hover:text-foreground"
								>
									<span class="sr-only">Add Wisp to</span>
									{guild.name}
								</span>
							</a>
						</li>
					{/each}
				</ul>
			</section>
		{/if}
	{/if}

	{#if hidden > 0}
		<p class="text-xs text-muted-foreground">
			{hidden === 1
				? "1 server is hidden because you don't own or administer it"
				: `${hidden} servers are hidden because you don't own or administer them`}
		</p>
	{/if}
</main>
