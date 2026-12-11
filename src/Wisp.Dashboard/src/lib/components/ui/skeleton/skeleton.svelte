<script lang="ts">
	import { cn, type WithElementRef, type WithoutChildren } from "#lib/utils.js";
	import type { HTMLAttributes } from "svelte/elements";

	let {
		ref = $bindable(null),
		class: className,
		...restProps
	}: WithoutChildren<WithElementRef<HTMLAttributes<HTMLDivElement>>> = $props();
</script>

<div
	bind:this={ref}
	data-slot="skeleton"
	class={cn("skeleton bg-muted relative overflow-hidden rounded-md", className)}
	{...restProps}
></div>

<style>
	.skeleton {
		--l0: color-mix(in oklch, var(--foreground) 5%, transparent);
		--l1: color-mix(in oklch, var(--foreground) 9%, transparent);
		--l2: color-mix(in oklch, var(--foreground) 14%, transparent);
		--l3: color-mix(in oklch, var(--foreground) 20%, transparent);
	}

	.skeleton::before,
	.skeleton::after {
		content: '';
		position: absolute;
		inset: 0;
		background-attachment: fixed;
		mask: url("data:image/svg+xml,<svg xmlns='http://www.w3.org/2000/svg' width='18' height='18'><rect x='0' y='0' width='2' height='2' fill-opacity='0.35'/><rect x='3' y='0' width='2' height='2' fill-opacity='0.56'/><rect x='6' y='0' width='2' height='2' fill-opacity='0.88'/><rect x='9' y='0' width='2' height='2' fill-opacity='0.82'/><rect x='12' y='0' width='2' height='2' fill-opacity='0.93'/><rect x='15' y='0' width='2' height='2' fill-opacity='0.69'/><rect x='0' y='3' width='2' height='2' fill-opacity='0.88'/><rect x='3' y='3' width='2' height='2' fill-opacity='0.42'/><rect x='6' y='3' width='2' height='2' fill-opacity='0.87'/><rect x='9' y='3' width='2' height='2' fill-opacity='0.76'/><rect x='12' y='3' width='2' height='2' fill-opacity='0.86'/><rect x='15' y='3' width='2' height='2' fill-opacity='0.72'/><rect x='0' y='6' width='2' height='2' fill-opacity='0.41'/><rect x='3' y='6' width='2' height='2' fill-opacity='0.66'/><rect x='6' y='6' width='2' height='2' fill-opacity='0.86'/><rect x='9' y='6' width='2' height='2' fill-opacity='0.83'/><rect x='12' y='6' width='2' height='2' fill-opacity='0.70'/><rect x='15' y='6' width='2' height='2' fill-opacity='0.91'/><rect x='0' y='9' width='2' height='2' fill-opacity='0.74'/><rect x='3' y='9' width='2' height='2' fill-opacity='0.56'/><rect x='6' y='9' width='2' height='2' fill-opacity='0.84'/><rect x='9' y='9' width='2' height='2' fill-opacity='0.68'/><rect x='12' y='9' width='2' height='2' fill-opacity='0.39'/><rect x='15' y='9' width='2' height='2' fill-opacity='0.42'/><rect x='0' y='12' width='2' height='2' fill-opacity='0.45'/><rect x='3' y='12' width='2' height='2' fill-opacity='0.64'/><rect x='6' y='12' width='2' height='2' fill-opacity='0.43'/><rect x='9' y='12' width='2' height='2' fill-opacity='0.62'/><rect x='12' y='12' width='2' height='2' fill-opacity='0.57'/><rect x='15' y='12' width='2' height='2' fill-opacity='0.79'/><rect x='0' y='15' width='2' height='2' fill-opacity='0.76'/><rect x='3' y='15' width='2' height='2' fill-opacity='0.48'/><rect x='6' y='15' width='2' height='2' fill-opacity='0.70'/><rect x='9' y='15' width='2' height='2' fill-opacity='0.74'/><rect x='12' y='15' width='2' height='2' fill-opacity='0.36'/><rect x='15' y='15' width='2' height='2' fill-opacity='0.42'/></svg>") 0 0 / 18px 18px;
	}

	.skeleton::before {
		background-image:
			radial-gradient(
				150px 110px at 30% 40%,
				var(--l3) 0 30%,
				var(--l2) 0 60%,
				var(--l1) 0 100%,
				transparent 0
			),
			radial-gradient(
				110px 90px at 76% 72%,
				var(--l2) 0 45%,
				var(--l1) 0 100%,
				transparent 0
			),
			linear-gradient(var(--l0), var(--l0));
		background-size:
			480px 320px,
			480px 320px,
			auto;
		animation: drift 12s steps(160) infinite;
	}

	.skeleton::after {
		mask-position: 9px 6px;
		background-image: radial-gradient(
			120px 100px at 50% 50%,
			var(--l2) 0 35%,
			var(--l1) 0 100%,
			transparent 0
		);
		background-size: 360px 300px;
		animation: drift-back 9s steps(120) infinite;
	}

	@keyframes drift {
		to {
			background-position:
				480px 320px,
				480px 320px,
				0 0;
		}
	}

	@keyframes drift-back {
		to {
			background-position: -360px 300px;
		}
	}

	@media (prefers-reduced-motion: reduce) {
		.skeleton::before,
		.skeleton::after {
			animation: none;
		}
	}
</style>
