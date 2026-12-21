import { AxiosError, type AxiosResponse } from 'axios'
import { afterEach, describe, expect, it } from 'vitest'
import i18n from '../i18n'
import { getApiErrorMessage } from './apiError'

function apiError(data: unknown, status = 400): AxiosError {
  const response = {
    data,
    status,
    statusText: 'Bad Request',
    headers: {},
    config: {},
  } as AxiosResponse
  return new AxiosError('Request failed', 'ERR_BAD_REQUEST', undefined, undefined, response)
}

describe('getApiErrorMessage', () => {
  afterEach(async () => {
    await i18n.changeLanguage('en')
  })

  it('translates a known code with args in English', () => {
    const error = apiError({
      code: 'account.passwordTooShort',
      message: 'Password must be at least 10 characters.',
      args: { min: 10 },
    })

    expect(getApiErrorMessage(error, 'fallback')).toBe('Password must be at least 10 characters.')
  })

  it('translates a known code with args in Turkish', async () => {
    await i18n.changeLanguage('tr')
    const error = apiError({
      code: 'account.passwordTooShort',
      message: 'Password must be at least 10 characters.',
      args: { min: 10 },
    })

    expect(getApiErrorMessage(error, 'fallback')).toBe('Parola en az 10 karakter olmalı.')
  })

  it('falls back to the server message for an unknown code', () => {
    const error = apiError({ code: 'unknown.code', message: 'Server message.' })

    expect(getApiErrorMessage(error, 'fallback')).toBe('Server message.')
  })

  it('returns the fallback when there is no code or message', () => {
    expect(getApiErrorMessage(apiError({}), 'fallback')).toBe('fallback')
    expect(getApiErrorMessage(new Error('network'), 'fallback')).toBe('fallback')
  })
})
