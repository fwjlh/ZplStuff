const allowedLicenseIds = new Set([
    "MIT",
    "Apache-2.0",
    "BSD-2-Clause",
    "BSD-3-Clause",
    "ISC",
    "0BSD",
    "CC0-1.0",
    "Unlicense",
    "Zlib"
]);
const maximumExpressionLength = 512;
const maximumParenthesisDepth = 16;

export function isApprovedSpdxExpression(expression) {
    if (typeof expression !== "string" || expression.length === 0 || expression.length > maximumExpressionLength) {
        return false;
    }

    const tokens = tokenizeExpression(expression);
    if (!tokens || tokens.length === 0) return false;

    const state = { index: 0 };
    return parseOrExpression(tokens, state, 0) && state.index === tokens.length;
}

function tokenizeExpression(expression) {
    const tokens = [];
    let index = 0;
    while (index < expression.length) {
        const character = expression[index];
        if (/\s/.test(character)) {
            index++;
            continue;
        }
        if (character === "(" || character === ")") {
            tokens.push(character);
            index++;
            continue;
        }

        const start = index;
        while (index < expression.length && /[A-Za-z0-9.+-]/.test(expression[index])) index++;
        if (start === index) return null;
        tokens.push(expression.slice(start, index));
    }
    return tokens;
}

function parseOrExpression(tokens, state, depth) {
    if (!parseAndExpression(tokens, state, depth)) return false;
    while (tokens[state.index] === "OR") {
        state.index++;
        if (!parseAndExpression(tokens, state, depth)) return false;
    }
    return true;
}

function parseAndExpression(tokens, state, depth) {
    if (!parsePrimaryExpression(tokens, state, depth)) return false;
    while (tokens[state.index] === "AND") {
        state.index++;
        if (!parsePrimaryExpression(tokens, state, depth)) return false;
    }
    return true;
}

function parsePrimaryExpression(tokens, state, depth) {
    const token = tokens[state.index];
    if (token === "(") {
        if (depth >= maximumParenthesisDepth) return false;
        state.index++;
        if (!parseOrExpression(tokens, state, depth + 1) || tokens[state.index] !== ")") return false;
        state.index++;
        return true;
    }
    if (!allowedLicenseIds.has(token) || token === "AND" || token === "OR") return false;
    state.index++;
    return true;
}
