<script lang="ts">
	import Logo from '#lib/components/layout/logo.svelte';
	import { IconChevronDown } from '@tabler/icons-svelte';
	import { fade, fly } from 'svelte/transition';
	import { prefersReducedMotion } from 'svelte/motion';

	const commands = [
		{ name: 'join-roles', description: 'Roles given to new members' },
		{ name: 'temp-voice', description: 'Temporary voice channels' }
	];

	const roles = [
		{ name: 'Member', hue: 250 },
		{ name: 'Verified', hue: 150 }
	];

	type Card = 'empty' | 'picked' | 'enabled';
	type Step = { input: string; card: Card | null; caption: string; ms: number };

	const steps: Step[] = [
		{ input: '', card: null, caption: 'Every feature has its own command', ms: 1200 },
		{ input: '/', card: null, caption: 'Every feature has its own command', ms: 1800 },
		{ input: '/join', card: null, caption: 'An admin runs /join-roles', ms: 700 },
		{ input: '/join-roles', card: null, caption: 'An admin runs /join-roles', ms: 1200 },
		{ input: '', card: 'empty', caption: 'Wisp replies with its settings', ms: 2200 },
		{ input: '', card: 'picked', caption: 'Picked roles are saved straight away', ms: 2200 },
		{
			input: '',
			card: 'enabled',
			caption: 'Once enabled, new members get the roles when they join',
			ms: 3200
		}
	];

	let index = $state(0);
	let step = $derived(prefersReducedMotion.current ? steps[steps.length - 1] : steps[index]);

	$effect(() => {
		if (prefersReducedMotion.current) return;
		const timer = setTimeout(() => (index = (index + 1) % steps.length), steps[index].ms);
		return () => clearTimeout(timer);
	});

	let matches = $derived(
		step.input.startsWith('/') ? commands.filter((c) => c.name.startsWith(step.input.slice(1))) : []
	);
</script>

{#snippet avatar()}
	<span class="grid size-8 shrink-0 place-items-center rounded-full bg-muted">
		<Logo class="size-6" sizes="24px" />
	</span>
{/snippet}

{#snippet role(r: { name: string; hue: number })}
	<span
		class="rounded px-1 font-medium"
		style:color="oklch(0.6 0.12 {r.hue})"
		style:background-color="oklch(0.6 0.12 {r.hue} / 0.15)"
	>
		@{r.name}
	</span>
{/snippet}

<figure class="flex w-full max-w-96 flex-col gap-3 select-none md:w-96">
	<div
		class="relative flex h-64 flex-col justify-end gap-3 rounded-lg bg-card p-3 text-sm ring-1 ring-foreground/10"
		role="img"
		aria-label="An admin runs /join-roles in Discord, picks roles in Wisp's reply and enables it"
	>
		<div aria-hidden="true" class="contents">
			{#if step.card}
				<div class="flex gap-3" transition:fade={{ duration: 200 }}>
					{@render avatar()}
					<div class="flex min-w-0 flex-1 flex-col gap-1">
						<span class="font-medium">Wisp</span>
						<div
							class="flex flex-col gap-2 rounded-md border-l-4 bg-muted/60 p-3 transition-colors duration-300"
							style:border-left-color={step.card === 'enabled'
								? 'oklch(0.62 0.15 150)'
								: 'var(--border)'}
						>
							<span class="font-semibold">🎭 Join roles</span>
							<div class="flex items-center justify-between gap-2">
								<span>
									<span class="font-semibold">Status:</span>
									{step.card === 'enabled' ? 'enabled' : 'disabled'}
								</span>
								{#if step.card === 'enabled'}
									<span
										class="rounded bg-[oklch(0.55_0.17_25)] px-2.5 py-1 text-xs font-medium text-white"
									>
										Disable
									</span>
								{:else}
									<span
										class={[
											'rounded bg-[oklch(0.55_0.13_150)] px-2.5 py-1 text-xs font-medium text-white',
											step.card === 'empty' && 'opacity-50'
										]}
									>
										Enable
									</span>
								{/if}
							</div>
							<span class="text-muted-foreground">
								{#if step.card === 'empty'}
									No roles picked yet.
								{:else}
									New members get: {@render role(roles[0])}
									{@render role(roles[1])}
								{/if}
							</span>
							<div
								class="flex h-8 items-center justify-between rounded border bg-background px-2 text-xs"
							>
								{#if step.card === 'empty'}
									<span class="text-muted-foreground">Pick the roles new members get</span>
								{:else}
									<span>{roles.map((r) => r.name).join(', ')}</span>
								{/if}
								<IconChevronDown class="size-4 text-muted-foreground" />
							</div>
						</div>
					</div>
				</div>
			{/if}

			<div class="relative">
				{#if matches.length > 0}
					<ul
						class="absolute inset-x-0 bottom-full mb-2 flex flex-col gap-0.5 rounded-md bg-popover p-1 shadow-md ring-1 ring-foreground/10"
						transition:fly={{ y: 4, duration: 150 }}
					>
						{#each matches as command, i (command.name)}
							<li class={['flex items-center gap-2 rounded px-2 py-1.5', i === 0 && 'bg-accent']}>
								<span class="font-medium">/{command.name}</span>
								<span class="truncate text-muted-foreground">{command.description}</span>
							</li>
						{/each}
					</ul>
				{/if}
				<div class="flex h-10 items-center rounded-md bg-muted px-3">
					{#if step.input}
						<span>{step.input}</span>
						<span class="ml-px h-4 w-px animate-pulse bg-foreground"></span>
					{:else}
						<span class="text-muted-foreground">Message #general</span>
					{/if}
				</div>
			</div>
		</div>
	</div>

	<figcaption class="grid h-10 text-sm text-muted-foreground" aria-hidden="true">
		{#key step.caption}
			<span
				class="[grid-area:1/1]"
				in:fade={{ duration: 200, delay: 150 }}
				out:fade={{ duration: 150 }}
			>
				{step.caption}
			</span>
		{/key}
	</figcaption>
</figure>
