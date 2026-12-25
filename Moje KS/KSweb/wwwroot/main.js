import { dotnet } from './_framework/dotnet.js'

const is_browser = typeof window != "undefined";
if (!is_browser) throw new Error(`Expected to be running in a browser`);

// W linku od nauczyciela zmienia się tylko część po #, a wtedy przeglądarka sama nie wczytuje strony od nowa
globalThis.addEventListener("hashchange", () => globalThis.location.reload());

const dotnetRuntime = await dotnet
	.withDiagnosticTracing(false)
	.withApplicationArgumentsFromQuery()
	.create();

const config = dotnetRuntime.getConfig();

await dotnetRuntime.runMain(config.mainAssemblyName, [globalThis.location.href]);
