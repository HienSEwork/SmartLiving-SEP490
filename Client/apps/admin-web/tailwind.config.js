/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        forest: { 900: "#173d32", 700: "#3c8562", 100: "#d9eadf" },
      },
    },
  },
  plugins: [],
};
