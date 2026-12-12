<script lang="ts">
	import type { WorkflowStatus } from '#lib/api/v1/types.gen.ts';
	import { STATUS } from '#lib/workflows.ts';

	let { status, enabled = true }: { status: WorkflowStatus; enabled?: boolean } = $props();

	let s = $derived(STATUS[status]);
</script>

<span
	class={[
		'inline-flex h-5 shrink-0 items-center gap-1.5 rounded-full px-2 text-[0.625rem] font-medium whitespace-nowrap',
		s.badge === 'draft'
			? 'border border-dashed border-foreground/40 text-muted-foreground'
			: enabled
				? 'bg-muted'
				: 'border text-muted-foreground'
	]}
>
	<span
		class={[
			'size-1.5 rounded-full',
			s.dot === 'full' && 'bg-current',
			s.dot === 'hollow' && 'ring-[1.5px] ring-current ring-inset',
			s.dot === 'half' &&
				'bg-[linear-gradient(90deg,currentColor_50%,transparent_50%)] ring-[1.5px] ring-current ring-inset'
		]}
		aria-hidden="true"
	></span>
	{s.label}{status !== 'Draft' && !enabled ? ' · Off' : ''}
</span>
