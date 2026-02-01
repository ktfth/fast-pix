FROM node:20-alpine
WORKDIR /repo/tests/newman

COPY tests/newman/package*.json /repo/tests/newman/
RUN npm ci --omit=optional

COPY postman /repo/postman
COPY tests/newman /repo/tests/newman

CMD ["npm", "test"]
