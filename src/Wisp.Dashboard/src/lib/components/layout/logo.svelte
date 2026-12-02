<script lang="ts">
	import type { ClassValue } from 'svelte/elements';

	let { class: className, sizes }: { class?: ClassValue; sizes: string } = $props();
</script>

<span class={['block shrink-0', className]}>
	<enhanced:img
		src="#lib/assets/wisp-logo-l.webp?w=96;64;32"
		{sizes}
		alt=""
		class="block size-full dark:hidden"
	/>
	<enhanced:img
		src="#lib/assets/wisp-logo-d.webp?w=96;64;32"
		{sizes}
		alt=""
		class="hidden size-full dark:block"
	/>
</span>
