import { flushPromises, mount } from '@vue/test-utils'
import { defineComponent, h } from 'vue'
import { createMemoryHistory, createRouter } from 'vue-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/http'
import { useEditPage } from '../useEditPage'
import { useNotice } from '../useNotice'

interface Values {
  name: string
}

function setup(
  id: number | undefined,
  overrides: Partial<Parameters<typeof useEditPage<Values>>[0]> = {},
) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/:pathMatch(.*)*', component: { render: () => null } }],
  })
  // Same guard as the app router, so the notice must be shown after navigating, not before.
  router.beforeEach(() => {
    useNotice().clearNotice()
  })
  const options = {
    id: () => id,
    empty: () => ({ name: '' }),
    load: vi.fn<(id: number) => Promise<Values>>().mockResolvedValue({ name: 'Loaded' }),
    create: vi.fn<(values: Values) => Promise<unknown>>().mockResolvedValue({}),
    update: vi.fn<(id: number, values: Values) => Promise<void>>().mockResolvedValue(),
    fields: ['name'],
    listPath: '/items',
    ...overrides,
  }

  let page!: ReturnType<typeof useEditPage<Values>>
  mount(
    defineComponent({
      setup() {
        page = useEditPage<Values>(options)
        return () => h('div')
      },
    }),
    { global: { plugins: [router] } },
  )
  return { page, options, router }
}

describe('useEditPage', () => {
  const { notice, clearNotice } = useNotice()
  beforeEach(() => clearNotice())

  it('starts from empty values when creating, and creates on save', async () => {
    const { page, options, router } = setup(undefined)
    expect(page.initialValues.value).toEqual({ name: '' })

    await page.save({ name: 'New' })

    expect(options.create).toHaveBeenCalledWith({ name: 'New' })
    expect(options.update).not.toHaveBeenCalled()
    expect(router.currentRoute.value.path).toBe('/items')
    expect(notice.value).toBe('Created New.')
  })

  it('loads values when editing, and updates the same id on save', async () => {
    const { page, options } = setup(7)
    await flushPromises()
    expect(page.initialValues.value).toEqual({ name: 'Loaded' })

    await page.save({ name: 'Changed' })

    expect(options.update).toHaveBeenCalledWith(7, { name: 'Changed' })
    expect(notice.value).toBe('Saved Changed.')
  })

  it('keeps the user on the page with field errors when saving fails', async () => {
    const problem = { status: 400, errors: { name: ['Name is required.'] } }
    const { page, router } = setup(undefined, {
      create: vi
        .fn<(values: Values) => Promise<unknown>>()
        .mockRejectedValue(new ApiError(400, problem)),
    })

    await page.save({ name: '' })

    expect(page.errors.value).toEqual({ fields: { name: ['Name is required.'] }, general: null })
    expect(page.submitting.value).toBe(false)
    expect(router.currentRoute.value.path).not.toBe('/items')
    expect(notice.value).toBeNull()
  })

  it('reports a load failure', async () => {
    const { page } = setup(7, {
      load: vi
        .fn<(id: number) => Promise<Values>>()
        .mockRejectedValue(new ApiError(404, { detail: 'Not found.' })),
    })
    await flushPromises()

    expect(page.loadError.value).toBe('Not found.')
    expect(page.initialValues.value).toBeNull()
  })
})
