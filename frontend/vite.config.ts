import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  plugins: [react()],
  // El navegador solo habla con esta dirección, así que la cookie de sesión nunca cruza de un sitio a otro.
  server: { port: 5180, strictPort: true, proxy: { '/api': 'http://localhost:5100' } },
  test: { environment: 'jsdom' },
});
