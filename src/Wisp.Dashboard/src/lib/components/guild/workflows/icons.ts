import {
	IconCalendar,
	IconCalendarUser,
	IconClock,
	IconDice5,
	IconFolderPlus,
	IconFolderX,
	IconHash,
	IconHeadphones,
	IconHeadphonesOff,
	IconHourglass,
	IconMathSymbols,
	IconMessage,
	IconMessagePlus,
	IconMessageX,
	IconMoodMinus,
	IconMoodPlus,
	IconPuzzle,
	IconRepeat,
	IconRobot,
	IconShieldPlus,
	IconShieldX,
	IconTag,
	IconTagOff,
	IconTerminal2,
	IconTextSize,
	IconUserMinus,
	IconUserPlus
} from '@tabler/icons-svelte';

const icons: Record<string, typeof IconTag> = {
	'trigger.member_join': IconUserPlus,
	'trigger.member_leave': IconUserMinus,
	'trigger.voice_join': IconHeadphones,
	'trigger.voice_leave': IconHeadphonesOff,
	'trigger.message': IconMessagePlus,
	'trigger.message_delete': IconMessageX,
	'trigger.reaction_add': IconMoodPlus,
	'trigger.reaction_remove': IconMoodMinus,
	'trigger.role_create': IconShieldPlus,
	'trigger.role_delete': IconShieldX,
	'trigger.channel_create': IconFolderPlus,
	'trigger.channel_delete': IconFolderX,
	'trigger.schedule': IconClock,
	'trigger.interval': IconRepeat,
	'trigger.command': IconTerminal2,
	'condition.has_role': IconTag,
	'condition.is_bot': IconRobot,
	'condition.member_since': IconCalendarUser,
	'condition.account_age': IconCalendar,
	'condition.text': IconTextSize,
	'condition.compare': IconMathSymbols,
	'condition.chance': IconDice5,
	'condition.cooldown': IconHourglass,
	'action.send_message': IconMessage,
	'action.create_channel': IconHash,
	'action.add_role': IconTag,
	'action.remove_role': IconTagOff
};

export const nodeIcon = (type: string) => icons[type] ?? IconPuzzle;

export const TRIGGER_TILE =
	'bg-amber-400/15 text-amber-700 ring-1 ring-amber-500/60 ring-inset dark:text-amber-300 dark:ring-amber-400/50';
