<script lang="ts">
	import { Handle, Position, useUpdateNodeInternals, type NodeProps } from '@xyflow/svelte';

	import PinGlyph from './pin-glyph.svelte';

	import { getEditor } from './context.ts';
	import { nodeIcon } from './icons.ts';
	import { inputsOf, templateParts, type FlowNode } from '#lib/workflows.ts';
	import { IconAlertTriangle, IconCheck, IconX } from '@tabler/icons-svelte';

	let { id, data, selected }: NodeProps<FlowNode> = $props();

	const editor = getEditor();
	const updateNodeInternals = useUpdateNodeInternals();

	let def = $derived(editor.catalog.get(data.type));
	let ins = $derived(def ? inputsOf(def, data.values) : []);
	let outs = $derived(def?.outputs ?? []);
	let rows = $derived(
		Array.from({ length: Math.max(ins.length, outs.length) }, (_, i) => ({
			in: ins[i],
			out: outs[i]
		}))
	);
	let pinKey = $derived([...ins, ...outs].map((p) => p.id).join('|'));

	$effect(() => {
		void pinKey;
		updateNodeInternals(id);
	});

	let problems = $derived(editor.problems.get(id));
	let step = $derived(editor.run?.steps.get(id));
	let skipped = $derived(!!editor.run?.done && !step);
	let Icon = $derived(nodeIcon(data.type));

	let kind = $derived(def?.kind ?? 'Action');

	const text = (key: string) => (typeof data.values[key] === 'string' ? data.values[key] : '');

	function wired(pin: string, side: 'in' | 'out') {
		return editor.edges.some((e) =>
			side === 'in'
				? e.target === id && e.targetHandle === pin
				: e.source === id && e.sourceHandle === pin
		);
	}

	function chip(pin: { id: string; type: string; literal?: boolean }) {
		if (!pin.literal || wired(pin.id, 'in')) return null;
		const value = text(pin.id);
		if (!value)
			return { text: pin.type === 'Channel' ? 'Pick a channel' : 'Pick a role', empty: true };
		return pin.type === 'Channel'
			? { text: `# ${editor.channelName(value) ?? 'unknown'}`, empty: false }
			: { text: `@${editor.roleName(value) ?? 'unknown'}`, empty: false };
	}

	let template = $derived(def?.fields?.find((f) => f.kind === 'Template'));

	let summary = $derived.by(() => {
		const v = data.values;
		switch (data.type) {
			case 'trigger.member_join':
				return v.ignoreBots === false
					? 'Every new member, bots too'
					: 'Every new member, skips bots';
			case 'trigger.voice': {
				const when = def?.fields
					?.find((f) => f.id === 'event')
					?.choices?.find((c) => c.value === v.event)?.label;
				const where = text('channel')
					? (editor.channelName(text('channel')) ?? 'unknown channel')
					: 'any channel';
				return `${when ?? 'Joins'} · ${where}`;
			}
			case 'trigger.schedule':
				return `${text('cron') || 'No schedule'} · ${text('timeZone') || 'UTC'}`;
			case 'condition.account_age':
				return `Older than ${typeof v.days === 'number' ? v.days : 7} days?`;
			default:
				return null;
		}
	});

	let badge = $derived(
		step
			? step.failed
				? { kind: 'fail', text: 'Failed' }
				: {
						kind: 'ok',
						text:
							step.output === 'yes'
								? 'Yes'
								: step.output === 'no'
									? 'No'
									: `${step.milliseconds ?? 0} ms`
					}
			: null
	);
</script>

<div
	class={[
		'wf-node',
		`k-${kind.toLowerCase()}`,
		selected && 'is-selected',
		problems && 'is-problem',
		step?.failed && 'is-failed',
		skipped && 'is-skipped'
	]}
>
	{#if problems}
		<span class="wf-flag" title={problems.join(' ')}><IconAlertTriangle /></span>
	{/if}
	{#if badge}
		<span class={['wf-badge', badge.kind === 'fail' && 'is-fail']}>
			{#if badge.kind === 'fail'}<IconX />{:else}<IconCheck />{/if}
			{badge.text}
		</span>
	{/if}
	<div class="wf-head">
		<span class="wf-icon"><Icon /></span>
		<span class="wf-name">
			<span class="wf-kind">{kind}</span>
			<span class="wf-title">{def?.title ?? data.type}</span>
		</span>
	</div>
	<div class="wf-rows">
		{#each rows as row, i (i)}
			<div class="wf-row">
				<div class="wf-side wf-in">
					{#if row.in}
						<Handle
							type="target"
							position={Position.Left}
							id={row.in.id}
							class="wf-pin"
							title={`${row.in.label || 'Run'} (${row.in.type.toLowerCase()})`}
						>
							<PinGlyph type={row.in.type} on={wired(row.in.id, 'in')} />
						</Handle>
						<span class={['wf-label', row.in.id.startsWith('tpl:') && 'is-tpl']}>
							{row.in.label}
						</span>
						{@const c = chip(row.in)}
						{#if c}
							<span class={['wf-chip', c.empty && 'is-empty']}>{c.text}</span>
						{/if}
					{/if}
				</div>
				<div class="wf-side wf-out">
					{#if row.out}
						<span class="wf-label">{row.out.label}</span>
						<Handle
							type="source"
							position={Position.Right}
							id={row.out.id}
							class="wf-pin"
							title={`${row.out.label || 'Then'} (${row.out.type.toLowerCase()})`}
						>
							<PinGlyph type={row.out.type} on={wired(row.out.id, 'out')} />
						</Handle>
					{/if}
				</div>
			</div>
		{/each}
	</div>
	{#if template || summary}
		<div class="wf-foot">
			{#if template}
				{@const value = text(template.id)}
				{#if value}
					{#each templateParts(value) as part, i (i)}
						<span class={[part.placeholder && 'is-tpl']}>{part.text}</span>
					{/each}
				{:else}
					<span class="is-empty">No {template.label.toLowerCase()} yet</span>
				{/if}
			{:else}
				{summary}
			{/if}
		</div>
	{/if}
</div>
