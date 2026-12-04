import { describe, expect, it } from 'vitest'
import { useNotice } from '@/composables/useNotice'
import router from '../index'

describe('router', () => {
  it.each(['/consoles/abc', '/consoles/1', '/nothing-here'])('shows not found for %s', (path) => {
    expect(router.resolve(path).name).toBe('not-found')
  })

  it('still matches real pages', () => {
    expect(router.resolve('/consoles/1/edit').name).toBe('console-edit')
    expect(router.resolve('/manufacturers/new').name).toBe('manufacturer-new')
  })

  it('clears the success notice when the next navigation starts', async () => {
    const { notice, showNotice } = useNotice()
    showNotice('Saved NES.')

    await router.push('/consoles?search=n')

    expect(notice.value).toBeNull()
  })
})
