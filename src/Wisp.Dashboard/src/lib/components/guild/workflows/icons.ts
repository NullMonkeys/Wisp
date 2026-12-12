import {
	IconCalendar,
	IconClock,
	IconHash,
	IconMessage,
	IconPuzzle,
	IconTag,
	IconTagOff,
	IconTerminal2,
	IconUserPlus,
	IconVolume
} from '@tabler/icons-svelte';

const icons: Record<string, typeof IconTag> = {
	'trigger.member_join': IconUserPlus,
	'trigger.voice': IconVolume,
	'trigger.schedule': IconClock,
	'trigger.command': IconTerminal2,
	'condition.account_age': IconCalendar,
	'condition.has_role': IconTag,
	'action.send_message': IconMessage,
	'action.create_channel': IconHash,
	'action.add_role': IconTag,
	'action.remove_role': IconTagOff
};

export const nodeIcon = (type: string) => icons[type] ?? IconPuzzle;
