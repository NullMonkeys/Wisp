<script lang="ts">
	import { SvelteFlowProvider } from '@xyflow/svelte';

	import WorkflowEditor from '#lib/components/guild/workflows/workflow-editor.svelte';

	import type { PageProps } from './$types';

	let { data, params }: PageProps = $props();
</script>

<svelte:head>
	<title>{data.workflow.name} | Workflows | {data.guild.name} | Wisp</title>
</svelte:head>

{#key data.workflow.id}
	<SvelteFlowProvider>
		<WorkflowEditor
			guildId={params.id}
			workflow={data.workflow}
			catalogNodes={data.nodes}
			maxNodes={data.maxNodes}
			runs={data.runs}
			channels={data.channels}
			roles={data.roles?.filter((r) => r.id !== params.id) ?? null}
		/>
	</SvelteFlowProvider>
{/key}
