// Design tokens. Use these names in components; do not write hex values in class names.
// brand = actions, links, selection. slate = text, borders, surfaces. emerald/amber/rose = status only.
const brand = {
  50: "#EFF5FF",
  100: "#DBE8FE",
  200: "#BFD7FD",
  300: "#93BCFB",
  400: "#5C98F5",
  500: "#2478EA",
  600: "#0B5FD9", // primary, matches the theme-color of index.html
  700: "#0A4FB5",
  800: "#0B4293",
  900: "#0E3875",
  950: "#0B1B3F",
};

/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      fontFamily: {
        sans: ['"Plus Jakarta Sans"', 'system-ui', 'sans-serif'],
        serif: ['"Playfair Display"', 'Georgia', 'serif'],
        script: ['"Dancing Script"', 'cursive'],
      },
      colors: {
        brand,
        blue: brand, // existing blue-* classes follow the brand color
        navy: { 900: "#0B1B3F", 950: "#071A3D" },
      },
      boxShadow: {
        card: "0 4px 20px rgba(11, 27, 63, 0.05)",
        "card-hover": "0 8px 30px rgba(11, 27, 63, 0.09)",
        soft: "0 2px 10px rgba(11, 27, 63, 0.03)",
        glass: "0 8px 32px 0 rgba(31, 38, 135, 0.07)",
      },
      // Two corner sizes in practice: controls 8–10px, cards and dialogs 12px (pills stay rounded-full).
      borderRadius: {
        md: "8px",
        lg: "8px",
        xl: "10px",
        "2xl": "12px",
        "3xl": "12px",
      },
    },
  },
  plugins: [],
};
