<script lang="ts">
	import type { WorkflowPinType } from '#lib/api/v1/types.gen.ts';
	import { PIN_GLYPHS } from '#lib/workflows.ts';

	let { type, on = false }: { type: WorkflowPinType; on?: boolean } = $props();
</script>

<svg
	width="12"
	height="12"
	class={['wf-glyph', on && 'is-on', type === 'Any' && 'is-any']}
	aria-hidden="true"
>
	<path d={PIN_GLYPHS[type]} />
</svg>
