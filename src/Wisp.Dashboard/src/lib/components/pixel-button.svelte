<script lang="ts">
	import type { HTMLButtonAttributes } from 'svelte/elements';
	import { prefersReducedMotion } from 'svelte/motion';
	import { cn } from '#lib/utils.js';
	import { Spinner } from '#lib/components/ui/spinner/index.ts';

	let {
		busy = false,
		disabled,
		class: className,
		children,
		...restProps
	}: HTMLButtonAttributes & { busy?: boolean } = $props();

	const CELL = 3;
	const SQUARE = 2;

	type Cell = { x: number; y: number; base: number; glow: number; phase: number; speed: number };
	type Ripple = { x: number; y: number; start: number };

	let button = $state<HTMLButtonElement>();
	let canvas = $state<HTMLCanvasElement>();

	let cells: Cell[] = [];
	let ripples: Ripple[] = [];
	let pointer = { x: 0, y: 0, inside: false };
	let frame = 0;
	let redraw = () => {};

	$effect(() => {
		if (!button || !canvas) return;
		const host = button;
		const ctx = canvas.getContext('2d')!;
		let dpr = 1;

		function layout() {
			dpr = window.devicePixelRatio || 1;
			const width = host.clientWidth;
			const height = host.clientHeight;
			canvas!.width = Math.round(width * dpr);
			canvas!.height = Math.round(height * dpr);
			const cols = Math.floor((width + CELL - SQUARE) / CELL);
			const rows = Math.floor((height + CELL - SQUARE) / CELL);
			const left = Math.floor((width - (cols * CELL - (CELL - SQUARE))) / 2);
			const top = Math.floor((height - (rows * CELL - (CELL - SQUARE))) / 2);
			cells = Array.from({ length: cols * rows }, (_, i) => ({
				x: left + (i % cols) * CELL,
				y: top + Math.floor(i / cols) * CELL,
				base: 0.03 + Math.random() * 0.09,
				glow: 0,
				phase: Math.random() * Math.PI * 2,
				speed: 0.6 + Math.random() * 0.8
			}));
			draw(performance.now());
		}

		function draw(now: number) {
			const still = prefersReducedMotion.current;
			ctx.clearRect(0, 0, canvas!.width, canvas!.height);
			ctx.fillStyle = getComputedStyle(host).color;
			ripples = ripples.filter((r) => now - r.start < 700);
			let active = !still && (pointer.inside || ripples.length > 0 || busy);

			for (const cell of cells) {
				const cx = cell.x + SQUARE / 2;
				const cy = cell.y + SQUARE / 2;
				let alpha = cell.base;

				if (!still) {
					const dx = cx - pointer.x;
					const dy = cy - pointer.y;
					const target = pointer.inside ? 0.3 * Math.exp(-(dx * dx + dy * dy) / 120) : 0;
					cell.glow += (target - cell.glow) * 0.2;
					if (cell.glow > 0.004) active = true;
					alpha += cell.glow;

					for (const ripple of ripples) {
						const age = now - ripple.start;
						const band = 1 - Math.abs(Math.hypot(cx - ripple.x, cy - ripple.y) - age * 0.2) / 4;
						if (band > 0) alpha += band * 0.5 * (1 - age / 700);
					}

					if (busy) {
						const wave = Math.sin(now * 0.003 * cell.speed + cell.phase);
						if (wave > 0.88 && cx > 24) alpha += ((wave - 0.88) / 0.12) * 0.3;
					}
				}

				ctx.globalAlpha = Math.min(alpha, 0.55);
				ctx.fillRect(
					Math.round(cell.x * dpr),
					Math.round(cell.y * dpr),
					Math.round(SQUARE * dpr),
					Math.round(SQUARE * dpr)
				);
			}

			cancelAnimationFrame(frame);
			if (active) frame = requestAnimationFrame(draw);
		}

		function locate(event: PointerEvent) {
			const box = host.getBoundingClientRect();
			pointer = { x: event.clientX - box.left, y: event.clientY - box.top, inside: true };
		}

		function onmove(event: PointerEvent) {
			locate(event);
			draw(performance.now());
		}

		function onleave() {
			pointer = { ...pointer, inside: false };
			draw(performance.now());
		}

		function ondown(event: PointerEvent) {
			locate(event);
			ripples.push({ x: pointer.x, y: pointer.y, start: performance.now() });
			draw(performance.now());
		}

		redraw = () => draw(performance.now());

		const resize = new ResizeObserver(layout);
		resize.observe(host);
		const theme = new MutationObserver(() => draw(performance.now()));
		theme.observe(document.documentElement, { attributeFilter: ['class', 'style'] });
		host.addEventListener('pointermove', onmove);
		host.addEventListener('pointerleave', onleave);
		host.addEventListener('pointerdown', ondown);

		return () => {
			cancelAnimationFrame(frame);
			resize.disconnect();
			theme.disconnect();
			host.removeEventListener('pointermove', onmove);
			host.removeEventListener('pointerleave', onleave);
			host.removeEventListener('pointerdown', ondown);
		};
	});

	$effect(() => {
		void prefersReducedMotion.current;
		if (busy) pointer = { ...pointer, inside: false };
		redraw();
	});
</script>

<button
	bind:this={button}
	type="button"
	data-slot="button"
	disabled={disabled || busy}
	class={cn(
		'relative isolate inline-flex h-7 shrink-0 items-center justify-center gap-1 overflow-hidden rounded-md border border-transparent bg-primary bg-clip-padding px-2 text-xs/relaxed font-medium whitespace-nowrap text-primary-foreground transition-[translate] outline-none select-none has-data-[icon=inline-start]:pl-1.5',
		'focus-visible:border-ring focus-visible:ring-2 focus-visible:ring-ring/30',
		'active:translate-y-px disabled:pointer-events-none',
		!busy && 'disabled:opacity-50',
		'[&_svg]:pointer-events-none [&_svg]:shrink-0',
		className
	)}
	{...restProps}
>
	<canvas bind:this={canvas} class="pointer-events-none absolute inset-0 -z-10 size-full"></canvas>
	{#if busy}<Spinner data-icon="inline-start" class="size-3.5" />{/if}
	{@render children?.()}
</button>
