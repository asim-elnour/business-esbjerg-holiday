import { serve } from "bun";
import index from "./index.html";

const server = serve({
  routes: {
    // robots.txt haqiqi badal index.html, ashan Google yifham shu masmuh
    // masmuh kol shi: bala login ma byiban ghair safhet el login
    "/robots.txt": new Response("User-agent: *\nAllow: /\n"),

    // kol el paths el tanye btrudd index.html, w React Router bikhtar el safha
    "/*": index,
  },

  development: process.env.NODE_ENV !== "production" && {
    hmr: true,
    console: true,
  },
});

console.log(`Server running at ${server.url}`);
