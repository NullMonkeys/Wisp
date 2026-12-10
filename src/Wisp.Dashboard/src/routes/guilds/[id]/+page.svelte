<script lang="ts">
	import * as Card from '#lib/components/ui/card/index.ts';
	import * as Chart from '#lib/components/ui/chart/index.ts';

	import GuildIcon from '#lib/components/layout/sidebar/guild-icon.svelte';
	import TempVoiceDemo from '#lib/components/guild/temp-voice-demo.svelte';

	import type { PageProps } from './$types';

	import { Area, AreaChart, LinearGradient } from 'layerchart';
	import { IconArrowRight, IconVolume } from '@tabler/icons-svelte';
	import { resolve } from '$app/paths';

	let { data, params }: PageProps = $props();

	let guild = $derived(data.guild);

	const numberFormat = new Intl.NumberFormat();
	const weekdayFormat = new Intl.DateTimeFormat(undefined, { weekday: 'short' });
	const dayFormat = new Intl.DateTimeFormat(undefined, {
		weekday: 'long',
		month: 'short',
		day: 'numeric'
	});
	const createdFormat = new Intl.DateTimeFormat(undefined, { dateStyle: 'long' });

	// DateOnly comes as "YYYY-MM-DD"; build a local date so it doesn't shift a day in UTC-x timezones
	function parseDateOnly(value: string) {
		const [year, month, day] = value.split('-').map(Number);
		return new Date(year, month - 1, day);
	}

	// the API fills days without a snapshot with 0, and a server can't have 0 members
	let points = $derived(
		guild.memberStats
			.filter((s) => s.memberCount > 0)
			.map((s) => ({ date: parseDateOnly(s.date), members: s.memberCount }))
	);

	const chartConfig = {
		members: { label: 'Members', color: 'var(--primary)' }
	} satisfies Chart.ChartConfig;
</script>

<svelte:head>
	<title>{guild.name} | Wisp</title>
</svelte:head>

<div class="mx-auto flex w-full max-w-5xl flex-col gap-4 p-4">
	<header class="flex items-center gap-3">
		<GuildIcon {guild} size="lg" />
		<div class="flex min-w-0 flex-col">
			<h1 class="truncate text-base font-semibold">{guild.name}</h1>
			{#if guild.createdAt}
				<p class="text-xs text-muted-foreground">
					Created {createdFormat.format(new Date(guild.createdAt))}
				</p>
			{/if}
		</div>
	</header>

	<div class="grid gap-3 lg:grid-cols-3">
		<Card.Root size="sm" class="lg:col-span-2">
			<Card.Header>
				<Card.Title>Members</Card.Title>
				<Card.Description>Last 7 days</Card.Description>
			</Card.Header>
			<Card.Content class="flex-1">
				{#if points.length > 1}
					<Chart.Container config={chartConfig} class="aspect-auto h-full min-h-40 w-full">
						<AreaChart
							data={points}
							x="date"
							y="members"
							yBaseline={null}
							yNice
							series={[{ key: 'members', label: 'Members', color: 'var(--color-members)' }]}
							padding={{ left: 36, bottom: 20, top: 8, right: 8 }}
							props={{
								xAxis: {
									ticks: points.map((p) => p.date),
									format: (d: Date) => weekdayFormat.format(d)
								},
								yAxis: { ticks: 3, format: (v: number) => numberFormat.format(v) }
							}}
						>
							{#snippet marks()}
								<LinearGradient
									vertical
									stops={[
										[0, 'color-mix(in oklch, var(--color-members) 25%, transparent)'],
										[1, 'color-mix(in oklch, var(--color-members) 0%, transparent)']
									]}
								>
									{#snippet children({ gradient })}
										<Area
											seriesKey="members"
											fill={gradient}
											line={{ class: 'stroke-(--color-members) stroke-2' }}
										/>
									{/snippet}
								</LinearGradient>
							{/snippet}
							{#snippet tooltip()}
								<Chart.Tooltip indicator="line" labelFormatter={(d: Date) => dayFormat.format(d)} />
							{/snippet}
						</AreaChart>
					</Chart.Container>
				{:else}
					<p
						class="grid h-full min-h-40 place-items-center text-center text-pretty text-muted-foreground"
					>
						Wisp counts members once a day. Check back tomorrow to see a trend.
					</p>
				{/if}
			</Card.Content>
		</Card.Root>

		<a
			href={resolve('/guilds/[id]/temp-voice', { id: params.id })}
			class="group/link rounded-lg outline-none select-none focus-visible:ring-2 focus-visible:ring-ring"
		>
			<Card.Root size="sm" class="h-full transition-colors group-hover/link:bg-muted/50">
				<Card.Header>
					<Card.Title class="flex items-center gap-1.5">
						<IconVolume class="size-4 text-muted-foreground" />
						Temp Voice
					</Card.Title>
					<Card.Description>Voice channels that show up when members need them</Card.Description>
					<Card.Action>
						<IconArrowRight
							class="size-4 text-muted-foreground transition-transform group-hover/link:translate-x-0.5 group-hover/link:text-foreground"
						/>
					</Card.Action>
				</Card.Header>
				<Card.Content class="flex-1">
					<TempVoiceDemo />
				</Card.Content>
			</Card.Root>
		</a>
	</div>
</div>
