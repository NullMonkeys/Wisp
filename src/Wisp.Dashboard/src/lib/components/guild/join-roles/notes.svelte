<script lang="ts">
	import * as Alert from '#lib/components/ui/alert/index.ts';

	import type { RoleDto } from '#lib/api/v1/types.gen.ts';

	import { IconArrowBigUpLines, IconRobot } from '@tabler/icons-svelte';

	let { botRole, blocked }: { botRole: RoleDto | null; blocked: number } = $props();

	const amber =
		'border-amber-500/30 bg-amber-400/10 text-amber-800 *:data-[slot=alert-description]:text-amber-800/90 dark:text-amber-200 dark:*:data-[slot=alert-description]:text-amber-200/90';
</script>

<div class="flex flex-col gap-3">
	<Alert.Root class={blocked ? amber : ''}>
		<IconArrowBigUpLines />
		<Alert.Title>Wisp’s role must be higher</Alert.Title>
		<Alert.Description>
			<p>
				Discord only lets Wisp give roles below its highest role{#if botRole},
					<strong class="font-medium text-foreground">{botRole.name}</strong>{/if}. To give a role
				higher up, drag Wisp’s role above it in Server Settings → Roles.
			</p>
			{#if blocked}
				<p>
					{blocked === 1 ? '1 picked role is' : `${blocked} picked roles are`} not below Wisp’s role anymore.
					Move Wisp’s role up or remove {blocked === 1 ? 'it' : 'them'}.
				</p>
			{/if}
		</Alert.Description>
	</Alert.Root>

	<Alert.Root>
		<IconRobot />
		<Alert.Title>Use one bot for join roles</Alert.Title>
		<Alert.Description>
			Wisp sets a new member’s roles in a single update. If another bot also gives roles when
			members join, one can overwrite what the other gave, so don’t use both.
		</Alert.Description>
	</Alert.Root>
</div>
