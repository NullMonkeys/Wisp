<script lang="ts">
	import { Switch } from '#lib/components/ui/switch/index.ts';

	import HubCard from '#lib/components/guild/temp-voice/hub-card.svelte';
	import Stats from '#lib/components/guild/temp-voice/stats.svelte';
	import ChannelList from '#lib/components/guild/temp-voice/channel-list.svelte';
	import OffCard from '#lib/components/guild/temp-voice/off-card.svelte';
	import DisableDialog from '#lib/components/guild/temp-voice/disable-dialog.svelte';

	import type { PageProps } from './$types';

	import { toggleTempVoice } from '#lib/api/v1/sdk.gen.ts';
	import { TempVoiceStream } from '#lib/temp-voice.svelte.ts';
	import { IconVolume } from '@tabler/icons-svelte';
	import { fade } from 'svelte/transition';
	import { ms } from '#lib/components/guild/temp-voice/motion.ts';
	import { invalidate } from '$app/navigation';
	import { toast } from 'svelte-sonner';

	let { data, params }: PageProps = $props();

	let config = $derived(data.config);

	// a change from anywhere (this page, another admin, Discord) reloads the config and hub names
	const live = new TempVoiceStream({
		onConfigChange: () => void invalidate('app:temp-voice')
	});

	let guildId = $derived(params.id);
	$effect(() => live.connect(guildId));

	let channels = $derived(live.channels);

	let pending = $state<'enable' | 'disable' | null>(null);
	let confirmOpen = $state(false);

	// show where the switch is headed while the request runs
	let checked = $derived(pending ? pending === 'enable' : !!config.enabled);

	async function setEnabled(enabled: boolean) {
		pending = enabled ? 'enable' : 'disable';
		try {
			const { data: updated, error } = await toggleTempVoice({
				path: { id: params.id },
				body: { enabled }
			});

			if (!updated) {
				toast.error(enabled ? "Couldn't turn on Temp Voice" : "Couldn't turn off Temp Voice", {
					description: error?.detail ?? 'Try again in a moment.'
				});
				return;
			}

			// reload the config and the channel list, which now has (or lacks) the hub
			await invalidate('app:temp-voice');
			confirmOpen = false;
			toast.success(enabled ? 'Temp Voice is on' : 'Temp Voice is off');
		} finally {
			pending = null;
		}
	}

	function onSwitch(value: boolean) {
		// turning off deletes channels, so ask first
		if (value) void setEnabled(true);
		else confirmOpen = true;
	}
</script>

<svelte:head>
	<title>Temp Voice | {data.guild.name} | Wisp</title>
</svelte:head>

<div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4">
	<header class="flex flex-wrap items-center gap-3">
		<span class="grid size-10 shrink-0 place-items-center rounded-lg bg-muted">
			<IconVolume class="size-5" />
		</span>
		<div class="flex min-w-48 flex-1 flex-col">
			<h1 class="text-base font-semibold">Temp Voice</h1>
			<p class="text-xs text-muted-foreground">
				Members join a hub and get a voice channel of their own. Wisp deletes it once it’s empty.
			</p>
		</div>
		<label class="flex items-center gap-2 text-sm font-medium">
			{checked ? 'On' : 'Off'}
			<Switch bind:checked={() => checked, onSwitch} disabled={pending !== null} />
		</label>
	</header>

	<!-- out is instant so the two states never overlap -->
	{#if config.enabled}
		<div class="flex flex-col gap-4" in:fade={{ duration: ms(200) }}>
			<div class="grid gap-3 lg:grid-cols-3">
				<HubCard
					guildId={params.id}
					{config}
					channels={data.channels}
					recreating={pending === 'enable'}
					onrecreate={() => setEnabled(true)}
					onrefresh={() => invalidate('app:temp-voice')}
				/>
				<Stats {channels} loading={live.status !== 'offline'} />
			</div>

			<ChannelList {channels} status={live.status} />
		</div>
	{:else}
		<div in:fade={{ duration: ms(200) }}>
			<OffCard enabling={pending === 'enable'} onenable={() => setEnabled(true)} />
		</div>
	{/if}
</div>

<DisableDialog
	bind:open={confirmOpen}
	{channels}
	disabling={pending === 'disable'}
	onconfirm={() => setEnabled(false)}
/>
