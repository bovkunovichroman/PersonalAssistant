/** @type {import('tailwindcss').Config} */

// Colours come from CSS variables (see src/index.css) that hold "R G B" channels,
// so a single `dark` class on <html> flips the whole Telegram palette and
// Tailwind opacity modifiers such as `bg-accent/10` keep working.
const channel = (name) => `rgb(var(${name}) / <alpha-value>)`;

export default {
  darkMode: 'class',
  content: ['./index.html', './src/**/*.{ts,tsx}'],
  theme: {
    extend: {
      colors: {
        app: channel('--c-bg'),
        panel: channel('--c-panel'),
        hover: channel('--c-hover'),
        line: channel('--c-border'),
        ink: channel('--c-text'),
        muted: channel('--c-muted'),
        accent: {
          DEFAULT: channel('--c-accent'),
          hover: channel('--c-accent-hover'),
        },
        priority: {
          urgent: '#e53935',
          high: '#fb8c00',
          medium: '#fdd835',
          low: '#43a047',
        },
      },
      fontFamily: {
        sans: [
          '-apple-system',
          'BlinkMacSystemFont',
          'system-ui',
          'Roboto',
          'Helvetica Neue',
          'Segoe UI',
          'sans-serif',
        ],
      },
      borderRadius: {
        tg: '10px',
      },
      scale: {
        98: '0.98',
      },
      keyframes: {
        shake: {
          '0%, 100%': { transform: 'translateX(0)' },
          '20%': { transform: 'translateX(-8px)' },
          '40%': { transform: 'translateX(8px)' },
          '60%': { transform: 'translateX(-5px)' },
          '80%': { transform: 'translateX(5px)' },
        },
        'slide-up': {
          from: { transform: 'translateY(100%)' },
          to: { transform: 'translateY(0)' },
        },
        'fade-in': {
          from: { opacity: '0' },
          to: { opacity: '1' },
        },
        'scale-in': {
          from: { opacity: '0', transform: 'scale(0.96)' },
          to: { opacity: '1', transform: 'scale(1)' },
        },
        'check-pop': {
          '0%': { transform: 'scale(0.6)', opacity: '0' },
          '60%': { transform: 'scale(1.15)', opacity: '1' },
          '100%': { transform: 'scale(1)', opacity: '1' },
        },
      },
      animation: {
        shake: 'shake 0.4s ease-in-out',
        'slide-up': 'slide-up 0.28s cubic-bezier(0.22, 1, 0.36, 1)',
        'fade-in': 'fade-in 0.2s ease-out',
        'scale-in': 'scale-in 0.18s ease-out',
        'check-pop': 'check-pop 0.28s ease-out',
      },
    },
  },
  plugins: [],
};
