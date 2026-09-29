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
        '2xl': '18px',
        '3xl': '24px',
      },
    },
  },
  plugins: [],
};

