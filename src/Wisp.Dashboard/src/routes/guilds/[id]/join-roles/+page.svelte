<script lang="ts">
	import { Switch } from '#lib/components/ui/switch/index.ts';

	import OffCard from '#lib/components/guild/join-roles/off-card.svelte';
	import RolePicker from '#lib/components/guild/join-roles/role-picker.svelte';
	import Notes from '#lib/components/guild/join-roles/notes.svelte';

	import type { PageProps } from './$types';

	import { updateJoinRoles } from '#lib/api/v1/sdk.gen.ts';
	import { giveable, saveErrors } from '#lib/join-roles.ts';
	import { IconUserPlus } from '@tabler/icons-svelte';
	import { fade } from 'svelte/transition';
	import { ms } from '#lib/components/guild/temp-voice/motion.ts';
	import { invalidate } from '$app/navigation';
	import { toast } from 'svelte-sonner';

	let { data, params }: PageProps = $props();

	let config = $derived(data.config);
	let roles = $derived(data.roles);
	let botRole = $derived(roles?.find((r) => r.id === config.botRoleId) ?? null);

	let blocked = $derived(
		roles?.filter((r) => config.roleIds.includes(r.id) && giveable(r, botRole) !== 'yes').length ??
			0
	);

	let pending = $state<'enable' | 'disable' | 'save' | null>(null);

	let checked = $derived(
		pending === 'enable' ? true : pending === 'disable' ? false : !!config.enabled
	);

	async function save(enabled: boolean, roleIds: string[], kind: 'enable' | 'disable' | 'save') {
		pending = kind;
		try {
			const { data: updated, error } = await updateJoinRoles({
				path: { id: params.id },
				body: { enabled, roleIds }
			});

			if (!updated) {
				const failed = {
					enable: "Couldn't turn on Join Roles",
					disable: "Couldn't turn off Join Roles",
					save: "Couldn't save join roles"
				}[kind];
				const reasons = saveErrors(error, roleIds, roles ?? []);
				toast.error(failed, {
					description: reasons.length
						? reasons.join('\n')
						: (error?.detail ?? 'Try again in a moment.')
				});
				return;
			}

			await invalidate('app:join-roles');
			toast.success(
				{ enable: 'Join Roles is on', disable: 'Join Roles is off', save: 'Join roles saved' }[kind]
			);
		} finally {
			pending = null;
		}
	}

	function onSwitch(value: boolean) {
		void save(value, config.roleIds, value ? 'enable' : 'disable');
	}
</script>

<svelte:head>
	<title>Join Roles | {data.guild.name} | Wisp</title>
</svelte:head>

<div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4">
	<header class="flex flex-wrap items-center gap-3">
		<span class="grid size-10 shrink-0 place-items-center rounded-lg bg-muted">
			<IconUserPlus class="size-5" />
		</span>
		<div class="flex min-w-48 flex-1 flex-col">
			<h1 class="text-base font-semibold">Join Roles</h1>
			<p class="text-xs text-muted-foreground">
				Give new members roles automatically when they join.
			</p>
		</div>
		<label class="flex items-center gap-2 text-sm font-medium">
			{checked ? 'On' : 'Off'}
			<Switch bind:checked={() => checked, onSwitch} disabled={pending !== null} />
		</label>
	</header>

	{#if config.enabled}
		<div class="grid items-start gap-3 lg:grid-cols-3" in:fade={{ duration: ms(200) }}>
			<div class="lg:col-span-2">
				<RolePicker
					guildId={params.id}
					{roles}
					{botRole}
					saved={config.roleIds}
					saving={pending !== null}
					onsave={(roleIds: string[]) => save(true, roleIds, 'save')}
					onretry={() => invalidate('app:join-roles')}
				/>
			</div>
			<Notes {botRole} {blocked} />
		</div>
	{:else}
		<div in:fade={{ duration: ms(200) }}>
			<OffCard enabling={pending === 'enable'} onenable={() => onSwitch(true)} />
		</div>
	{/if}
</div>
