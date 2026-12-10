<script lang="ts">
	import Logo from '#lib/components/layout/logo.svelte';
	import { IconFlame, IconPlanet, IconRobot, IconServer } from '@tabler/icons-svelte';
	import { fade, fly } from 'svelte/transition';
	import { prefersReducedMotion } from 'svelte/motion';

	type Profile = { name: string; hue: number; icon?: typeof IconRobot; host: string };

	// the same bot, as different people might run it
	const profiles: Profile[] = [
		{ name: 'Wisp', hue: 290, host: 'a Raspberry Pi in the closet' },
		{ name: 'Pixel', hue: 230, icon: IconRobot, host: 'a $5 VPS' },
		{ name: 'Orbit', hue: 180, icon: IconPlanet, host: 'the homelab rack' },
		{ name: 'Ember', hue: 40, icon: IconFlame, host: 'our old gaming PC' }
	];

	let index = $state(0);
	let profile = $derived(prefersReducedMotion.current ? profiles[0] : profiles[index]);

	$effect(() => {
		if (prefersReducedMotion.current) return;
		const timer = setInterval(() => (index = (index + 1) % profiles.length), 3000);
		return () => clearInterval(timer);
	});
</script>

{#snippet swap(text: string)}
	<span class="grid">
		{#key text}
			<span
				class="[grid-area:1/1]"
				in:fly={{ y: 6, duration: 300, delay: 120 }}
				out:fade={{ duration: 150 }}
			>
				{text}
			</span>
		{/key}
	</span>
{/snippet}

<figure class="w-full max-w-80 select-none md:w-80">
	<div
		class="overflow-hidden rounded-lg bg-card text-sm ring-1 ring-foreground/10"
		role="img"
		aria-label="A Discord profile card for a bot running Wisp, shown with different names and avatars"
	>
		<div aria-hidden="true">
			<div
				class="h-20 transition-colors duration-700"
				style:background-color="oklch(0.72 0.1 {profile.hue})"
			></div>

			<div class="relative px-4">
				<div
					class="relative -mt-10 grid size-20 place-items-center rounded-full bg-card ring-6 ring-card"
				>
					{#key profile.name}
						<span
							class="grid size-full place-items-center rounded-full [grid-area:1/1]"
							style:background-color={profile.icon
								? `oklch(0.62 0.12 ${profile.hue})`
								: 'var(--muted)'}
							in:fade={{ duration: 300, delay: 120 }}
							out:fade={{ duration: 200 }}
						>
							{#if profile.icon}
								<profile.icon class="size-10 text-white" />
							{:else}
								<Logo class="size-16" sizes="64px" />
							{/if}
						</span>
					{/key}
					<span
						class="absolute right-0.5 bottom-0.5 size-5 rounded-full bg-[oklch(0.68_0.16_150)] ring-4 ring-card"
					></span>
				</div>
			</div>

			<div class="flex flex-col gap-3 p-4 pt-3">
				<div class="flex flex-col">
					<span class="flex items-center gap-2">
						<span class="text-xl font-semibold">
							{@render swap(profile.name)}
						</span>
						<span
							class="rounded px-1.5 py-0.5 text-[10px] font-semibold text-white transition-colors duration-700"
							style:background-color="oklch(0.55 0.12 {profile.hue})"
						>
							APP
						</span>
					</span>
					<span class="text-muted-foreground">
						{@render swap(profile.name.toLowerCase())}
					</span>
				</div>

				<div class="flex flex-col gap-1 rounded-md bg-muted/60 p-3">
					<span class="text-xs font-semibold">About me</span>
					<span class="flex items-center gap-1.5 text-muted-foreground">
						<IconServer class="size-4 shrink-0" />
						<span class="min-w-0 flex-1">
							{@render swap(`Runs on ${profile.host}`)}
						</span>
					</span>
				</div>
			</div>
		</div>
	</div>
</figure>
