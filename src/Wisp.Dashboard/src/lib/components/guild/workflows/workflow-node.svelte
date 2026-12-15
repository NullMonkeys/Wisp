<script lang="ts">
	import { Handle, Position, useUpdateNodeInternals, type NodeProps } from '@xyflow/svelte';

	import PinGlyph from './pin-glyph.svelte';

	import { getEditor } from './context.ts';
	import { nodeIcon } from './icons.ts';
	import { ids, inputsOf, templateParts, type FlowNode } from '#lib/workflows.ts';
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

	function chip(pin: { id: string; type: string; literal?: boolean; multiple?: boolean }) {
		if (!pin.literal || wired(pin.id, 'in')) return null;
		if (pin.multiple) {
			const picked = ids(data.values[pin.id]);
			return picked.length
				? {
						text: picked.map((r) => `@${editor.roleName(r) ?? 'unknown'}`).join(', '),
						empty: false
					}
				: { text: 'Pick roles', empty: true };
		}
		if (pin.type === 'Number') {
			const n = data.values[pin.id];
			return typeof n === 'number'
				? { text: String(n), empty: false }
				: { text: 'Set a number', empty: true };
		}
		const value = text(pin.id);
		if (pin.type === 'Emoji')
			return value ? { text: value, empty: false } : { text: 'Set an emoji', empty: true };
		if (!value)
			return { text: pin.type === 'Channel' ? 'Pick a channel' : 'Pick a role', empty: true };
		return pin.type === 'Channel'
			? { text: `# ${editor.channelName(value) ?? 'unknown'}`, empty: false }
			: { text: `@${editor.roleName(value) ?? 'unknown'}`, empty: false };
	}

	let template = $derived(def?.fields?.find((f) => f.kind === 'Template'));

	function every(count: unknown, unit: string) {
		const n = typeof count === 'number' ? count : 1;
		const u = unit || 'hours';
		return `${n} ${n === 1 ? u.replace(/s$/, '') : u}`;
	}

	let summary = $derived.by(() => {
		const v = data.values;
		switch (data.type) {
			case 'trigger.member_join':
			case 'trigger.member_leave':
				return v.ignoreBots === false ? 'Every member, bots too' : 'Every member, skips bots';
			case 'trigger.voice_join':
			case 'trigger.voice_leave':
			case 'trigger.message':
			case 'trigger.message_delete':
				return text('channel')
					? `In ${editor.channelName(text('channel')) ?? 'unknown channel'}`
					: 'In any channel';
			case 'trigger.reaction_add':
			case 'trigger.reaction_remove':
				return `${text('emoji') || 'Any emoji'} · ${text('message') ? 'one message' : 'any message'}`;
			case 'trigger.schedule':
				return `${text('cron') || 'No schedule'} · ${text('timeZone') || 'UTC'}`;
			case 'trigger.interval':
				return `Every ${every(v.every, text('unit'))}`;
			case 'condition.account_age':
				return `Account older than ${typeof v.days === 'number' ? v.days : 7} days?`;
			case 'condition.member_since':
				return `In the server over ${typeof v.days === 'number' ? v.days : 7} days?`;
			case 'condition.text': {
				const op =
					{ contains: 'Contains', equals: 'Is exactly', starts: 'Starts with' }[text('op')] ??
					'Contains';
				return `${op} “${text('value') || '…'}”?`;
			}
			case 'condition.compare': {
				const sign = { gt: '>', gte: '≥', eq: '=', lte: '≤', lt: '<' }[text('op')] ?? '>';
				return `Is the number ${sign} the other?`;
			}
			case 'condition.chance':
				return `Yes ${typeof v.percent === 'number' ? v.percent : 50}% of the time`;
			case 'condition.cooldown':
				return `Once every ${every(v.every, text('unit'))}`;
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
