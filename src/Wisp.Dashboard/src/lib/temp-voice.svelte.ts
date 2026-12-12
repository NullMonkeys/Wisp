import { streamTempVoiceEvents } from '#lib/api/v1/sdk.gen.ts';
import type { TempChannelInfo, TempVoiceEvent } from '#lib/api/v1/types.gen.ts';

export type TempVoiceStreamStatus = 'connecting' | 'live' | 'reconnecting' | 'offline';

// the server sends a heartbeat every 20s; a connection that's quiet for longer is dead
const STALE_AFTER_MS = 45_000;
const MAX_BACKOFF_MS = 30_000;

/**
 * Live view of a guild's temp channels, kept in sync over the temp voice event stream.
 * Call `connect` from an `$effect` and return its cleanup.
 */
export class TempVoiceStream {
	/** `null` until the first snapshot arrives */
	channels = $state<TempChannelInfo[] | null>(null);
	status = $state<TempVoiceStreamStatus>('connecting');

	#onConfigChange: () => void;

	constructor({ onConfigChange }: { onConfigChange: () => void }) {
		this.#onConfigChange = onConfigChange;
	}

	connect(guildId: string) {
		const controller = new AbortController();
		this.channels = null;
		this.status = 'connecting';
		void this.#run(guildId, controller.signal);
		return () => controller.abort();
	}

	// one attempt per call to the generated client, so we own the backoff (it never resets its own)
	// and can stop on errors that retrying won't fix
	async #run(guildId: string, signal: AbortSignal) {
		let failures = 0;
		let connectedBefore = false;

		while (!signal.aborted) {
			const attempt = new AbortController();
			const abortAttempt = () => attempt.abort();
			signal.addEventListener('abort', abortAttempt, { once: true });

			let lastEventAt = Date.now();
			const watchdog = setInterval(() => {
				if (Date.now() - lastEventAt > STALE_AFTER_MS) attempt.abort();
			}, 5_000);

			let error: unknown;
			try {
				const { stream } = await streamTempVoiceEvents({
					path: { id: guildId },
					signal: attempt.signal,
					sseMaxRetryAttempts: 1,
					onSseError: (e) => (error = e)
				});

				for await (const event of stream) {
					// don't let a late event from a closed stream land in the next guild's state
					if (signal.aborted) break;
					lastEventAt = Date.now();
					if (event.type === 'snapshot') {
						failures = 0;
						this.status = 'live';
						// the config may have changed while we were away
						if (connectedBefore) this.#onConfigChange();
						connectedBefore = true;
					}
					this.#apply(event);
				}
			} catch (e) {
				error = e;
			} finally {
				clearInterval(watchdog);
				signal.removeEventListener('abort', abortAttempt);
			}

			if (signal.aborted) return;

			if (isFatal(error)) {
				this.status = 'offline';
				return;
			}

			this.status = connectedBefore ? 'reconnecting' : 'connecting';
			failures++;
			const backoff = Math.min(1_000 * 2 ** (failures - 1), MAX_BACKOFF_MS);
			await sleep(backoff * (0.8 + Math.random() * 0.4), signal);
		}
	}

	#apply(event: TempVoiceEvent) {
		if (event.type === 'snapshot') {
			this.channels = event.channels;
			return;
		}
		if (event.type === 'config.updated') {
			this.#onConfigChange();
			return;
		}

		// events can overlap the snapshot (we subscribe before it's taken), so every change is idempotent
		const channels = this.channels;
		if (!channels) return;

		switch (event.type) {
			case 'channel.created':
				this.channels = [...channels.filter((c) => c.id !== event.channel.id), event.channel];
				break;
			case 'channel.updated': {
				const channel = channels.find((c) => c.id === event.channelId);
				if (channel) channel.name = event.name;
				break;
			}
			case 'channel.deleted':
				this.channels = channels.filter((c) => c.id !== event.channelId);
				break;
			case 'member.joined': {
				const channel = channels.find((c) => c.id === event.channelId);
				if (channel && !channel.members.some((m) => m.id === event.member.id)) {
					channel.members.push(event.member);
				}
				break;
			}
			case 'member.left': {
				const channel = channels.find((c) => c.id === event.channelId);
				if (channel) channel.members = channel.members.filter((m) => m.id !== event.userId);
				break;
			}
			case 'member.updated': {
				const channel = channels.find((c) => c.id === event.channelId);
				const index = channel?.members.findIndex((m) => m.id === event.member.id) ?? -1;
				if (channel && index !== -1) channel.members[index] = event.member;
				break;
			}
		}
	}
}

// the generated client reports HTTP failures only as `SSE failed: <status> <text>`
function isFatal(error: unknown) {
	const status = Number(/SSE failed: (\d{3})/.exec(String(error))?.[1]);
	return status === 401 || status === 403 || status === 404;
}

function sleep(ms: number, signal: AbortSignal) {
	return new Promise<void>((resolve) => {
		const timer = setTimeout(done, ms);
		signal.addEventListener('abort', done, { once: true });
		function done() {
			clearTimeout(timer);
			signal.removeEventListener('abort', done);
			resolve();
		}
	});
}
