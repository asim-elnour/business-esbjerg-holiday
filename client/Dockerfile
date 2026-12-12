FROM oven/bun:1-alpine
WORKDIR /app
# package.json w bun.lock awwal: lau ma itghayyaru, Docker bistakhdim el install el qadim
COPY package.json bun.lock ./
RUN bun install --frozen-lockfile
COPY . .
ENV NODE_ENV=production
# mish ka root, zay el API
USER bun
EXPOSE 3000
# Bun bibni el safha min src lamma yibda, fa ma mehtajin bun run build
CMD ["bun", "run", "start"]
