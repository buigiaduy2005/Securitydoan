# Build stage
FROM node:20-alpine AS build
WORKDIR /app

# Copy package files
COPY package*.json ./
RUN npm ci

# Copy source and build
COPY . .

# Update API URL for production
RUN sed -i "s|http://localhost:5000|http://192.168.1.247:5000|g" src/services/api.ts
RUN sed -i "s|http://localhost:5000|http://192.168.1.247:5000|g" src/services/signalr.ts

RUN npm run build

# Production stage with nginx
FROM nginx:alpine AS production
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
