<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Empty from '#lib/components/ui/empty/index.ts';
	import * as InputGroup from '#lib/components/ui/input-group/index.ts';
	import { Badge } from '#lib/components/ui/badge/index.ts';
	import { Button } from '#lib/components/ui/button/index.ts';
	import { Checkbox } from '#lib/components/ui/checkbox/index.ts';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	import type { RoleDto } from '#lib/api/v1/types.gen.ts';

	import { fade } from 'svelte/transition';
	import { ms } from '#lib/components/guild/temp-voice/motion.ts';
	import {
		giveable,
		MAX_JOIN_ROLES,
		roleColor,
		sameRoles,
		type Giveable
	} from '#lib/join-roles.ts';
	import { IconAlertTriangle, IconSearch, IconShieldOff } from '@tabler/icons-svelte';

	let {
		guildId,
		roles,
		botRole,
		saved,
		saving,
		onsave,
		onretry
	}: {
		guildId: string;
		// `null` when the role list couldn't be loaded
		roles: RoleDto[] | null;
		botRole: RoleDto | null;
		saved: string[];
		saving: boolean;
		onsave: (roleIds: string[]) => void;
		onretry: () => void;
	} = $props();

	const SEARCH_FROM = 12;

	// @everyone shares the guild's id and every member has it already
	let pickable = $derived(roles?.filter((r) => r.id !== guildId) ?? []);
	let known = $derived(new Set(pickable.map((r) => r.id)));

	// a role deleted in Discord drops out of the list; Wisp forgets it on its own
	let savedKnown = $derived(saved.filter((id) => known.has(id)));
	let picked = $derived(savedKnown);
	let dirty = $derived(!sameRoles(picked, savedKnown));

	let query = $state('');
	let shown = $derived(
		query.trim()
			? pickable.filter((r) => r.name.toLowerCase().includes(query.trim().toLowerCase()))
			: pickable
	);

	let full = $derived(picked.length >= MAX_JOIN_ROLES);
	let blocked = $derived(
		pickable.filter((r) => picked.includes(r.id) && giveable(r, botRole) !== 'yes').length
	);

	const reasons: Record<Exclude<Giveable, 'yes'>, string> = {
		managed: 'Managed by an integration',
		'above-wisp': 'Not below Wisp’s role'
	};

	function toggle(id: string, on: boolean) {
		picked = on ? [...picked, id] : picked.filter((x) => x !== id);
	}

	function reset() {
		picked = savedKnown;
	}
</script>

<Card.Root size="sm" class="pb-0">
	<Card.Header>
		<Card.Title>Roles to give</Card.Title>
		<Card.Description>
			New members get these once they accept the rules. Bots that join are skipped.
		</Card.Description>
		{#if roles}
			<Card.Action>
				<Badge variant="outline" class="text-muted-foreground tabular-nums">
					{picked.length}/{MAX_JOIN_ROLES} picked
				</Badge>
			</Card.Action>
		{/if}
	</Card.Header>

	{#if !roles}
		<Empty.Root class="border-t py-10">
			<Empty.Header>
				<Empty.Media variant="icon" class="rounded-full">
					<IconShieldOff class="text-muted-foreground" />
				</Empty.Media>
				<Empty.Title>Couldn’t load your server’s roles</Empty.Title>
				<Empty.Description>Discord may be slow to answer. Try again in a moment.</Empty.Description>
			</Empty.Header>
			<Empty.Content>
				<Button variant="outline" size="sm" onclick={onretry}>Try again</Button>
			</Empty.Content>
		</Empty.Root>
	{:else}
		{#if pickable.length > SEARCH_FROM}
			<div class="px-3">
				<InputGroup.Root>
					<InputGroup.Input
						placeholder="Search roles"
						aria-label="Search roles"
						bind:value={query}
					/>
					<InputGroup.Addon>
						<IconSearch />
					</InputGroup.Addon>
				</InputGroup.Root>
			</div>
		{/if}

		<ul class="flex flex-col" aria-label="Roles">
			{#each shown as role (role.id)}
				{@const can = giveable(role, botRole)}
				{@const checked = picked.includes(role.id)}
				{@const color = roleColor(role.color)}
				<li class="border-t">
					<label
						class="flex min-h-10 items-center gap-2.5 px-3 py-2 has-enabled:cursor-pointer has-enabled:hover:bg-muted/40 has-disabled:cursor-not-allowed has-disabled:opacity-60"
					>
						<Checkbox
							{checked}
							onCheckedChange={(on: boolean) => toggle(role.id, on)}
							disabled={saving || (!checked && (can !== 'yes' || full))}
							aria-label={role.name}
						/>
						<span
							class="size-2.5 shrink-0 rounded-full {color ? '' : 'bg-muted-foreground/40'}"
							style:background-color={color}
						></span>
						<span class="min-w-0 flex-1 truncate text-sm font-medium">{role.name}</span>
						{#if role.id === botRole?.id}
							<Badge variant="secondary">Wisp’s highest role</Badge>
						{:else if can !== 'yes'}
							<span
								class="inline-flex items-center gap-1 {checked
									? 'text-amber-700 dark:text-amber-300'
									: 'text-muted-foreground'}"
							>
								{#if checked}<IconAlertTriangle class="size-3.5" />{/if}
								{reasons[can]}
							</span>
						{/if}
					</label>
					{#if role.id === botRole?.id && !query.trim()}
						<div
							class="flex items-center gap-2 border-t border-dashed px-3 py-1.5 text-[0.6875rem] font-medium tracking-wide text-muted-foreground"
						>
							WISP CAN GIVE THE ROLES BELOW
						</div>
					{/if}
				</li>
			{:else}
				<li class="border-t px-3 py-6 text-center text-muted-foreground">
					{query.trim() ? `No roles match “${query.trim()}”` : 'This server has no roles yet.'}
				</li>
			{/each}
		</ul>

		<Card.Footer class="flex-wrap justify-between gap-2 border-t py-3">
			<span class="text-muted-foreground">
				{#if blocked}
					Remove roles Wisp can’t give before saving.
				{:else if full}
					That’s the most Wisp can give.
				{:else}
					New roles can take up to 2 minutes to show up here.
				{/if}
			</span>
			{#if dirty}
				<div class="flex gap-2" transition:fade={{ duration: ms(150) }}>
					<Button variant="ghost" size="sm" disabled={saving} onclick={reset}>Reset</Button>
					<Button size="sm" disabled={saving || blocked > 0} onclick={() => onsave(picked)}>
						{#if saving}<Spinner data-icon="inline-start" />{/if}
						Save
					</Button>
				</div>
			{/if}
		</Card.Footer>
	{/if}
</Card.Root>
