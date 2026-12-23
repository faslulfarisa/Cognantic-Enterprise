import { defineConfig, type UserConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { readFileSync } from 'node:fs'

export default defineConfig(({ command, isPreview }) => {
  const config: UserConfig = {
    plugins: [react()],
    resolve: {
      alias: {
        '@': '/src',
      },
    },
  }

  // P01 - Secure same-origin local development
  if (command === 'serve' && !isPreview) {
    const certificatePath = process.env.COGNANTIC_DEV_PFX
    const certificatePassword =
      process.env.COGNANTIC_DEV_PFX_PASSWORD

    if (!certificatePath || !certificatePassword) {
      throw new Error(
        'Configure the HTTPS development certificate before starting Vite.'
      )
    }

    config.server = {
      host: 'localhost',
      port: 5173,
      strictPort: true,

      https: {
        pfx: readFileSync(certificatePath),
        passphrase: certificatePassword,
      },

      proxy: {
        '/api/v1': {
          target: 'https://localhost:7443',
          changeOrigin: true,
          secure: true,
        },
      },
    }
  }

  return config
})