import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import { defineConfig, type Plugin } from 'vite';

const outDir = '../wwwroot/App_Plugins/uWarden.Security';

function fingerprintManifest(): Plugin {
  return {
    name: 'fingerprint-umbraco-package',
    apply: 'build',
    writeBundle(_, bundle) {
      const hash = createHash('sha256');
      for (const name of Object.keys(bundle).sort()) {
        const file = bundle[name];
        hash.update(name).update(file.type === 'chunk' ? file.code : file.source);
      }

      const version = hash.digest('hex').slice(0, 10);
      const manifest = readFileSync('public/umbraco-package.json', 'utf8');
      writeFileSync(`${outDir}/umbraco-package.json`, manifest.replace(/(\/App_Plugins\/[^"]+\.js)"/g, `$1?v=${version}"`));
    },
  };
}

export default defineConfig({
  base: '/App_Plugins/uWarden.Security/',
  plugins: [fingerprintManifest()],
  build: {
    lib: {
      entry: 'src/index.ts',
      formats: ['es'],
      fileName: 'uwarden-security',
    },
    outDir,
    emptyOutDir: true,
    sourcemap: true,
    rollupOptions: { external: [/^@umbraco/, /^@ucommons/] },
  },
});
