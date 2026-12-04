// Bundles src/fieldRequest.ts into the single .js file Dataverse stores as web resource new_/fieldrequest.js.
// Run with: npm run build
//
// A web resource is one classic script: it can't `import`, and `export` would be a syntax error. Dynamics calls
// handlers by a dotted name set in the form editor (FieldRequest.onLoad, FieldRequest.onStatusChange), so the
// bundle is an IIFE that puts the exports on the global FieldRequest.
// esbuild strips types but doesn't type-check: CI runs `npm run typecheck` before this.

import { build } from "esbuild";

await build({
  entryPoints: ["src/fieldRequest.ts"],
  outfile: "../solution/src/WebResources/new_/fieldrequest.js",
  bundle: true,
  format: "iife",
  globalName: "FieldRequest",
  // Model-driven apps run in current Edge/Chrome; es2020 is safely supported.
  target: "es2020",
  minify: false,
  logLevel: "info",
});
