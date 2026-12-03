import { describe, expect, it } from 'vitest'
import router from '../index'

describe('router', () => {
  it.each(['/consoles/abc', '/consoles/1', '/nothing-here'])('shows not found for %s', (path) => {
    expect(router.resolve(path).name).toBe('not-found')
  })

  it('still matches real pages', () => {
    expect(router.resolve('/consoles/1/edit').name).toBe('console-edit')
    expect(router.resolve('/manufacturers/new').name).toBe('manufacturer-new')
  })
})
