<script lang="ts">
	import * as DropdownMenu from '#lib/components/ui/dropdown-menu/index.ts';
	import ShortcutHint from '#lib/components/layout/shortcut-hint.svelte';

	import { keyshortcuts, shortcuts } from '#lib/shortcuts.ts';

	import { IconDeviceDesktop, IconMoon, IconSun, IconSunMoon } from '@tabler/icons-svelte';
	import { setMode, userPrefersMode } from 'mode-watcher';

	const modes = ['light', 'dark', 'system'] as const;
	const isMode = (value: string): value is (typeof modes)[number] =>
		(modes as readonly string[]).includes(value);
</script>

<DropdownMenu.Sub>
	<DropdownMenu.SubTrigger
		aria-keyshortcuts={keyshortcuts(shortcuts.theme)}
		class="[&>svg:last-child]:hidden"
	>
		<IconSunMoon />
		Theme
		<ShortcutHint shortcut={shortcuts.theme} />
	</DropdownMenu.SubTrigger>
	<DropdownMenu.SubContent>
		<DropdownMenu.RadioGroup
			value={userPrefersMode.current}
			onValueChange={(value: string) => isMode(value) && setMode(value)}
		>
			<DropdownMenu.RadioItem value="light">
				<IconSun />
				Light
			</DropdownMenu.RadioItem>
			<DropdownMenu.RadioItem value="dark">
				<IconMoon />
				Dark
			</DropdownMenu.RadioItem>
			<DropdownMenu.RadioItem value="system">
				<IconDeviceDesktop />
				System
			</DropdownMenu.RadioItem>
		</DropdownMenu.RadioGroup>
	</DropdownMenu.SubContent>
</DropdownMenu.Sub>
