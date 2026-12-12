import { getContext, setContext } from 'svelte';

import type { WorkflowRunStepDto } from '#lib/api/v1/types.gen.ts';
import type { Catalog, FlowEdge } from '#lib/workflows.ts';

export type EditorContext = {
	readonly catalog: Catalog;
	readonly edges: FlowEdge[];
	readonly problems: Map<string, string[]>;
	readonly run: { steps: Map<string, WorkflowRunStepDto>; done: boolean } | null;
	channelName(id: string): string | undefined;
	roleName(id: string): string | undefined;
};

const KEY = Symbol('workflow-editor');

export const setEditor = (editor: EditorContext) => setContext(KEY, editor);
export const getEditor = () => getContext<EditorContext>(KEY);
