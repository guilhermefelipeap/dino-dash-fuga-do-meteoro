package com.w10m.calculator.domain

import kotlin.test.Test
import kotlin.test.assertEquals
import kotlin.test.assertIs
import kotlin.test.assertTrue

class ExpressionEvaluatorTest {

    @Test
    fun `respects operator precedence`() {
        assertEquals(EvalResult.Value("14"), ExpressionEvaluator.evaluate("2+3*4"))
        assertEquals(EvalResult.Value("10"), ExpressionEvaluator.evaluate("20-2*5"))
    }

    @Test
    fun `evaluates parentheses and exponentiation`() {
        assertEquals(EvalResult.Value("25"), ExpressionEvaluator.evaluate("(2+3)^2"))
        assertEquals(EvalResult.Value("512"), ExpressionEvaluator.evaluate("2^3^2"))
        assertEquals(EvalResult.Value("4"), ExpressionEvaluator.evaluate("(-2)^2"))
        assertEquals(EvalResult.Value("-4"), ExpressionEvaluator.evaluate("-2^2"))
        assertEquals(EvalResult.Value("0.125"), ExpressionEvaluator.evaluate("2^-3"))
    }

    @Test
    fun `evaluates sqrt and scientific functions`() {
        assertEquals(EvalResult.Value("3"), ExpressionEvaluator.evaluate("sqrt(9)"))
        assertEquals(EvalResult.Value("0"), ExpressionEvaluator.evaluate("sin(0)"))
        assertEquals(EvalResult.Value("1"), ExpressionEvaluator.evaluate("cos(0)"))
        assertEquals(EvalResult.Value("0"), ExpressionEvaluator.evaluate("tan(0)"))
        assertEquals(EvalResult.Value("2"), ExpressionEvaluator.evaluate("log(100)"))
        assertEquals(EvalResult.Value("1"), ExpressionEvaluator.evaluate("ln(e)"))
        assertEquals(EvalResult.Value("1"), ExpressionEvaluator.evaluate("sin(pi/2)"))
        assertEquals(EvalResult.Value("-1"), ExpressionEvaluator.evaluate("cos(pi)"))
    }

    @Test
    fun `evaluates unary minus expressions`() {
        assertEquals(EvalResult.Value("-3"), ExpressionEvaluator.evaluate("-5+2"))
        assertEquals(EvalResult.Value("-5"), ExpressionEvaluator.evaluate("-(2+3)"))
        assertEquals(EvalResult.Value("-6"), ExpressionEvaluator.evaluate("2*-3"))
        assertEquals(EvalResult.Value("-4"), ExpressionEvaluator.evaluate("-sqrt(16)"))
    }

    @Test
    fun `evaluates constants and display operators`() {
        val piResult = assertIs<EvalResult.Value>(ExpressionEvaluator.evaluate("pi"))
        assertTrue(piResult.formatted.startsWith("3.14159"))

        val eResult = assertIs<EvalResult.Value>(ExpressionEvaluator.evaluate("e"))
        assertTrue(eResult.formatted.startsWith("2.71828"))

        assertEquals(EvalResult.Value("42"), ExpressionEvaluator.evaluate("6×7"))
        assertEquals(EvalResult.Value("4"), ExpressionEvaluator.evaluate("8÷2"))
        assertEquals(EvalResult.Value("5"), ExpressionEvaluator.evaluate("9−4"))
    }

    @Test
    fun `formats floating point results cleanly`() {
        assertEquals(EvalResult.Value("0.3"), ExpressionEvaluator.evaluate("0.1+0.2"))
        assertEquals(EvalResult.Value("0"), ExpressionEvaluator.evaluate("-0"))
        assertEquals(EvalResult.Value("1"), ExpressionEvaluator.evaluate("1E-10*10^10"))
    }

    @Test
    fun `returns Indefinido for division by zero without throwing`() {
        assertEquals(EvalResult.Error("Indefinido"), ExpressionEvaluator.evaluate("1/0"))
        assertEquals(EvalResult.Error("Indefinido"), ExpressionEvaluator.evaluate("5/(3-3)"))
        assertEquals(EvalResult.Error("Indefinido"), ExpressionEvaluator.evaluate("0/0"))
    }

    @Test
    fun `returns Erro for malformed expressions and domain errors without throwing`() {
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("sqrt(-1)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("(2+3"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("5++*2"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate(""))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("   "))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("2+3)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("()"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("sqrt()"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("log(0)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("log(-10)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("ln(0)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("ln(-1)"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("5+"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("*3"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("1.2.3"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("2 3"))
        assertEquals(EvalResult.Error("Erro"), ExpressionEvaluator.evaluate("abc"))
    }
}
