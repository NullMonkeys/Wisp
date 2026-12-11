<script lang="ts">
	import type { ClassValue } from 'svelte/elements';
	import { prefersReducedMotion } from 'svelte/motion';

	let {
		interactive = true,
		drift = false,
		class: className
	}: { interactive?: boolean; drift?: boolean; class?: ClassValue } = $props();

	const PITCH = 6;
	const SQUARE = 4;
	const SIGMA = 30;
	const REACH = SIGMA * 3;

	let host = $state<HTMLElement>();
	let canvas = $state<HTMLCanvasElement>();
	let redraw = () => {};

	function hash(x: number, y: number) {
		const h = Math.sin(x * 127.1 + y * 311.7) * 43758.5453;
		return h - Math.floor(h);
	}

	function noise(x: number, y: number) {
		const ix = Math.floor(x);
		const iy = Math.floor(y);
		const fx = x - ix;
		const fy = y - iy;
		const ux = fx * fx * (3 - 2 * fx);
		const uy = fy * fy * (3 - 2 * fy);
		const a = hash(ix, iy);
		const b = hash(ix + 1, iy);
		const c = hash(ix, iy + 1);
		const d = hash(ix + 1, iy + 1);
		return a + (b - a) * ux + (c - a) * uy + (a - b - c + d) * ux * uy;
	}

	function smoothstep(a: number, b: number, x: number) {
		const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
		return t * t * (3 - 2 * t);
	}

	$effect(() => {
		if (!host || !canvas) return;
		const box = host;
		const ctx = canvas.getContext('2d')!;
		const base = document.createElement('canvas');
		const baseCtx = base.getContext('2d')!;

		let dpr = 1;
		let cols = 0;
		let rows = 0;
		let color = '';
		let shade = new Float32Array(0);
		let visible = true;
		let last = 0;
		let glow = new Float32Array(0);
		let listed = new Uint8Array(0);
		let active: number[] = [];
		const pointer = { x: 0, y: 0, inside: false };
		let frame = 0;
		let running = false;

		function layout() {
			dpr = window.devicePixelRatio || 1;
			const width = box.clientWidth;
			const height = box.clientHeight;
			for (const c of [canvas!, base]) {
				c.width = Math.round(width * dpr);
				c.height = Math.round(height * dpr);
			}
			cols = Math.ceil(width / PITCH);
			rows = Math.ceil(height / PITCH);

			shade = new Float32Array(cols * rows);
			for (let i = 0; i < shade.length; i++) {
				const n = Math.sin((i % cols) * 12.9898 + Math.floor(i / cols) * 78.233) * 43758.5453;
				shade[i] = 0.025 + (n - Math.floor(n)) * 0.045;
			}
			glow = new Float32Array(cols * rows);
			listed = new Uint8Array(cols * rows);
			active = [];
			paintBase();
		}

		function square(target: CanvasRenderingContext2D, i: number) {
			const x = Math.round((i % cols) * PITCH * dpr);
			const y = Math.round(Math.floor(i / cols) * PITCH * dpr);
			const size = Math.round(SQUARE * dpr);
			target.fillRect(x, y, size, size);
		}

		function paintBase() {
			color = getComputedStyle(box).color;
			baseCtx.clearRect(0, 0, base.width, base.height);
			baseCtx.fillStyle = color;
			for (let i = 0; i < shade.length; i++) {
				baseCtx.globalAlpha = shade[i];
				square(baseCtx, i);
			}
			draw();
			start();
		}

		const drifting = () => drift && visible && !prefersReducedMotion.current;

		function draw(now = performance.now()) {
			ctx.clearRect(0, 0, canvas!.width, canvas!.height);
			if (drifting()) {
				const t = now / 1000;
				ctx.fillStyle = color;
				for (let i = 0; i < shade.length; i++) {
					const c = i % cols;
					const r = Math.floor(i / cols);
					const n =
						0.7 * noise(c * 0.07 + t * 0.08, r * 0.14 - t * 0.04) +
						0.3 * noise(c * 0.15 - t * 0.05, r * 0.3 + 9.1);
					const boost = Math.round((smoothstep(0.5, 0.78, n) * 0.06) / 0.015) * 0.015;
					ctx.globalAlpha = shade[i] + boost;
					square(ctx, i);
				}
			} else {
				ctx.globalAlpha = 1;
				ctx.drawImage(base, 0, 0);
			}

			const live = pointer.inside && !prefersReducedMotion.current;
			if (live) {
				const c0 = Math.max(0, Math.floor((pointer.x - REACH) / PITCH));
				const c1 = Math.min(cols - 1, Math.ceil((pointer.x + REACH) / PITCH));
				const r0 = Math.max(0, Math.floor((pointer.y - REACH) / PITCH));
				const r1 = Math.min(rows - 1, Math.ceil((pointer.y + REACH) / PITCH));
				for (let r = r0; r <= r1; r++) {
					for (let c = c0; c <= c1; c++) {
						const i = r * cols + c;
						const dx = c * PITCH + SQUARE / 2 - pointer.x;
						const dy = r * PITCH + SQUARE / 2 - pointer.y;
						const target = 0.125 * Math.exp(-(dx * dx + dy * dy) / (2 * SIGMA * SIGMA));
						if (target < 0.004 && !listed[i]) continue;
						if (!listed[i]) {
							listed[i] = 1;
							active.push(i);
						}
						glow[i] += (target - glow[i]) * 0.18;
					}
				}
			}

			ctx.fillStyle = color;
			const kept: number[] = [];
			for (const i of active) {
				const c = i % cols;
				const r = Math.floor(i / cols);
				const near =
					live &&
					Math.abs(c * PITCH - pointer.x) <= REACH &&
					Math.abs(r * PITCH - pointer.y) <= REACH;
				const next = near ? glow[i] : glow[i] * 0.9;
				if (next < 0.003) {
					glow[i] = 0;
					listed[i] = 0;
					continue;
				}
				glow[i] = next;
				kept.push(i);
				ctx.globalAlpha = next;
				square(ctx, i);
			}

			active = kept;
			return live || active.length > 0 || drifting();
		}

		function loop(now = performance.now()) {
			const busy = pointer.inside || active.length > 0;
			if (!busy && drifting() && now - last < 66) {
				frame = requestAnimationFrame(loop);
				return;
			}
			last = now;
			running = draw(now);
			if (running) frame = requestAnimationFrame(loop);
		}

		function start() {
			if (!running && drifting()) loop();
		}

		function onmove(event: PointerEvent) {
			if (!interactive) return;
			const b = box.getBoundingClientRect();
			pointer.x = event.clientX - b.left;
			pointer.y = event.clientY - b.top;
			const inside =
				event.pointerType === 'mouse' &&
				pointer.x >= 0 &&
				pointer.y >= 0 &&
				pointer.x <= b.width &&
				pointer.y <= b.height;
			pointer.inside = inside;
			if (inside && !running) loop();
		}

		function onleave() {
			pointer.inside = false;
		}

		redraw = paintBase;

		const resize = new ResizeObserver(layout);
		resize.observe(box);
		const intersection = new IntersectionObserver(([entry]) => {
			visible = entry.isIntersecting;
			if (visible) start();
			else pointer.inside = false;
		});
		intersection.observe(box);
		const theme = new MutationObserver(paintBase);
		theme.observe(document.documentElement, { attributeFilter: ['class', 'style'] });
		window.addEventListener('pointermove', onmove, { passive: true });
		document.documentElement.addEventListener('pointerleave', onleave);

		return () => {
			cancelAnimationFrame(frame);
			resize.disconnect();
			theme.disconnect();
			intersection.disconnect();
			window.removeEventListener('pointermove', onmove);
			document.documentElement.removeEventListener('pointerleave', onleave);
		};
	});

	$effect(() => {
		void prefersReducedMotion.current;
		redraw();
	});
</script>

<div
	bind:this={host}
	class={['pointer-events-none text-foreground select-none', className]}
	aria-hidden="true"
>
	<canvas bind:this={canvas} class="block size-full"></canvas>
</div>
