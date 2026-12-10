export function failureStatus({ response }: { response?: Response }) {
	const status = response?.status ?? 0;
	return status >= 400 && status <= 599 ? status : 502;
}
