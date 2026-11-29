const brand = {
  50: "#ecf4ff", 100: "#dcecff", 200: "#bedbfa", 300: "#97c5ef",
  400: "#65a4df", 500: "#377cc4", 600: "#185cc0", 700: "#154fa4",
  800: "#19467d", 900: "#153a64", 950: "#102940",
};

/** @type {import('tailwindcss').Config} */
export default {
  content: { relative: true, files: ["./index.html", "./src/**/*.{ts,tsx}"] },
  theme: {
    extend: {
      fontFamily: {
        sans: ['"Montserrat"', 'system-ui', 'sans-serif'],
        serif: ['"Palatino Linotype"', 'Georgia', 'serif'],
      },
      colors: {
        brand,
        blue: brand,
        navy: { 900: "#172c40", 950: "#102438" },
        slate: {
          50: "#f5f8fb", 100: "#eaf0f5", 200: "#dfe7ee", 300: "#bfccd9",
          400: "#7b8d9f", 500: "#52657a", 600: "#455b70", 700: "#32495e",
          800: "#273d52", 900: "#172c40", 950: "#102438",
        },
        emerald: {
          900: "#0d4e3f",
          800: "#126B57", // Primary deep emerald
          700: "#17826a",
          500: "#20B982", // Secondary fresh green
          100: "#E5F4EC",
          50: "#DDF3E9",
        },
        sl: {
          green: "#126B57",
          "green-fresh": "#20B982",
          "green-hover": "#0e5a49",
          navy: "#123B35",
          bg: "#F8FBF9",
          cream: "#F4F8F2",
          "soft-green": "#E5F4EC",
          "soft-mint": "#DDF3E9",
          border: "#E1E9E6",
          muted: "#60758A",
          blue: "#55AEE8",
          orange: "#F4A261",
        },
        forest: {
          900: "#102A43",
          700: "#18B878",
          100: "#DDF5EA",
        },
      },
      boxShadow: {
        card: "0 4px 20px rgba(30, 60, 50, 0.05)",
        "card-hover": "0 8px 30px rgba(30, 60, 50, 0.09)",
        soft: "0 2px 10px rgba(16, 42, 67, 0.03)",
        glass: "0 8px 32px 0 rgba(31, 38, 135, 0.07)",
      },
      borderRadius: {
        '2xl': '14px',
        '3xl': '18px',
      },
    },
  },
  plugins: [],
};

