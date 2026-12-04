// Bundles src/fieldRequest.ts into the single .js file Dataverse stores as the web resource new_/fieldrequest.js.
// Run with: npm run build
//
// Why bundle at all? A web resource is one plain script file the browser loads. It can't `import` anything,
// and Dynamics calls your handlers by a *dotted name* you type in the form editor, e.g. "FieldRequest.onLoad".
// So the bundle must (1) be one file, (2) put your exports on a global object with that name.
//
// esbuild docs for the options below: https://esbuild.github.io/api/

import { build } from "esbuild";

await build({
  // TODO 1: entryPoints: which file is the entry? (an array with one path)
    entryPoints: ["src/fieldRequest.ts"],
  // TODO 2: outfile: where the solution expects it. Relative to this folder, that's
  //         ../solution/src/WebResources/new_/fieldrequest.js
    outfile: "../solution/src/WebResources/new_/fieldrequest.js",
  bundle: true,

  // TODO 3: format: which output format wraps everything in one function and assigns the exports
    //         to a global variable? (choices: "iife", "cjs", "esm"). Why not "esm"?
    // Answer: "esm" is for modules, but we need a single script file that assigns to a global variable.
    format: "iife",
  // TODO 4: globalName: the name the form editor will use before ".onLoad". Pick one and write down
  //         the full handler names you'd type into the form's event settings.
    globalName: "FieldRequest",
  // TODO 5: target: which JavaScript version to compile down to. Model-driven apps run in current
    //         Edge/Chrome, so something like "es2020" is fine. (Why does this setting exist at all?)
    // Answer: This setting exists to ensure compatibility with older browsers or environments that may not support newer JavaScript features. By specifying a target, we can transpile our code to a version that is widely supported, ensuring that it runs correctly in the intended environment.
    target: "es2020", 
  // Optional: minify: true for production. Keep false while learning so you can read the output.
  minify: false,
  logLevel: "info",
});
