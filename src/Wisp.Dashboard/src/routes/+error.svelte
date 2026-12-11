<script lang="ts">
	import { page } from '$app/state';
	import { resolve } from '$app/paths';
	import { Button } from '#lib/components/ui/button/index.ts';
	import PixelField from '#lib/components/layout/pixel-field.svelte';
	import { IconArrowLeft, IconReload } from '@tabler/icons-svelte';

	let notFound = $derived(page.status === 404);
	let title = $derived(notFound ? 'Page not found' : 'Something went wrong');
	let message = $derived(
		notFound
			? "There's nothing at this address. It may have moved, or the link is wrong."
			: page.error?.message && page.error.message !== 'Internal Error'
				? page.error.message
				: 'An unexpected error happened. Try again, or come back later.'
	);

	const digits: Record<string, string[]> = {
		'0': ['.###.', '#...#', '#..##', '#.#.#', '##..#', '#...#', '.###.'],
		'1': ['..#..', '.##..', '..#..', '..#..', '..#..', '..#..', '.###.'],
		'2': ['.###.', '#...#', '....#', '...#.', '..#..', '.#...', '#####'],
		'3': ['####.', '....#', '....#', '.###.', '....#', '....#', '####.'],
		'4': ['...#.', '..##.', '.#.#.', '#..#.', '#####', '...#.', '...#.'],
		'5': ['#####', '#....', '####.', '....#', '....#', '#...#', '.###.'],
		'6': ['..##.', '.#...', '#....', '####.', '#...#', '#...#', '.###.'],
		'7': ['#####', '....#', '...#.', '..#..', '.#...', '.#...', '.#...'],
		'8': ['.###.', '#...#', '#...#', '.###.', '#...#', '#...#', '.###.'],
		'9': ['.###.', '#...#', '#...#', '.####', '....#', '...#.', '.##..']
	};

	const pitch = 9;
	let code = $derived(String(page.status).split(''));
	let columns = $derived(code.length * 6 - 1);
	let pixels = $derived(
		Array.from({ length: columns * 7 }, (_, i) => {
			const x = i % columns;
			const y = Math.floor(i / columns);
			const glyph = digits[code[Math.floor(x / 6)]];
			const on = x % 6 < 5 && glyph?.[y][x % 6] === '#';
			const delay = Math.round(((Math.sin(i * 12.9898) * 43758.5453) % 1) * 400);
			return { x, y, on, delay: Math.abs(delay) };
		}).filter((pixel) => pixel.on)
	);
</script>

<svelte:head>
	<title>{title} | Wisp</title>
</svelte:head>

<main class="relative isolate grid min-h-svh place-items-center overflow-hidden px-4">
	<PixelField drift class="absolute inset-x-0 top-0 -z-10 h-140 mask-b-from-40% mask-b-to-100%" />
	<div class="flex max-w-md flex-col items-center gap-4 text-center">
		<svg
			role="img"
			aria-label="Error {page.status}"
			viewBox="0 0 {columns * pitch - 1} {7 * pitch - 1}"
			width={columns * pitch - 1}
			height={7 * pitch - 1}
			class="mb-2 fill-foreground"
			shape-rendering="crispEdges"
		>
			{#each pixels as pixel (`${pixel.x}:${pixel.y}`)}
				<rect
					x={pixel.x * pitch}
					y={pixel.y * pitch}
					width={pitch - 1}
					height={pitch - 1}
					class="lit"
					style:animation-delay="{pixel.delay}ms"
				/>
			{/each}
		</svg>
		<div class="flex flex-col gap-2">
			<h1 class="text-2xl font-semibold tracking-tight text-balance">{title}</h1>
			<p class="text-pretty text-muted-foreground">{message}</p>
		</div>
		<div class="mt-2 flex flex-wrap justify-center gap-2">
			<Button href={resolve('/(site)')}>
				<IconArrowLeft />
				Back to home
			</Button>
			{#if !notFound}
				<Button variant="outline" onclick={() => location.reload()}>
					<IconReload />
					Try again
				</Button>
			{/if}
		</div>
	</div>
</main>

<style>
	.lit {
		animation: light 1ms steps(1, end) both;
	}

	@keyframes light {
		from {
			opacity: 0;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.lit {
			animation: none;
		}
	}
</style>
