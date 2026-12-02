import { flushPromises, mount } from '@vue/test-utils'
import { defineComponent, h } from 'vue'
import { createMemoryHistory, createRouter, RouterView, type LocationQuery } from 'vue-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/http'
import { useListQuery } from '../useListQuery'

type Load = (query: LocationQuery) => Promise<string[]>

async function setup(url: string, load: Load) {
  let list!: ReturnType<typeof useListQuery<string>>
  const ListPage = defineComponent({
    setup() {
      list = useListQuery<string>(load)
      return () => h('div')
    },
  })
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/items', component: ListPage },
      { path: '/other', component: { render: () => null } },
    ],
  })
  await router.push(url)
  await router.isReady()
  mount(RouterView, { global: { plugins: [router] } })
  await flushPromises()
  return { list, router }
}

describe('useListQuery', () => {
  afterEach(() => {
    vi.useRealTimers()
  })

  it('loads with the URL query and exposes sort state with defaults', async () => {
    const load = vi.fn<Load>().mockResolvedValue(['a'])

    const { list } = await setup('/items?search=sega&sort=releaseYear&dir=desc', load)

    expect(load).toHaveBeenCalledWith({ search: 'sega', sort: 'releaseYear', dir: 'desc' })
    expect(list.items.value).toEqual(['a'])
    expect(list.search.value).toBe('sega')
    expect([list.sort.value, list.dir.value]).toEqual(['releaseYear', 'desc'])
    expect(list.hasFilters.value).toBe(true)
  })

  it('toggles direction on the same column and resets it on a new one, keeping defaults out of the URL', async () => {
    const { list, router } = await setup('/items', vi.fn<Load>().mockResolvedValue([]))
    expect([list.sort.value, list.dir.value]).toEqual(['name', 'asc'])

    await list.toggleSort('name')
    expect(router.currentRoute.value.query).toEqual({ dir: 'desc' })

    await list.toggleSort('releaseYear')
    expect(router.currentRoute.value.query).toEqual({ sort: 'releaseYear' })

    await list.toggleSort('releaseYear')
    expect(router.currentRoute.value.query).toEqual({ sort: 'releaseYear', dir: 'desc' })

    await list.toggleSort('name')
    expect(router.currentRoute.value.query).toEqual({})
  })

  it('writes the trimmed search to the URL only after typing pauses', async () => {
    vi.useFakeTimers({ toFake: ['setTimeout', 'clearTimeout'] })
    const load = vi.fn<Load>().mockResolvedValue([])
    const { list, router } = await setup('/items', load)

    list.search.value = 'me'
    await flushPromises()
    vi.advanceTimersByTime(200)
    list.search.value = ' mega '
    await flushPromises()
    vi.advanceTimersByTime(299)
    expect(router.currentRoute.value.query).toEqual({})

    vi.advanceTimersByTime(1)
    await flushPromises()
    expect(router.currentRoute.value.query).toEqual({ search: 'mega' })
    expect(load).toHaveBeenLastCalledWith({ search: 'mega' })
    expect(load).toHaveBeenCalledTimes(2)
  })

  it('updates the search input when the URL changes from outside', async () => {
    const { list, router } = await setup('/items?search=sony', vi.fn<Load>().mockResolvedValue([]))

    await router.replace('/items')
    await flushPromises()

    expect(list.search.value).toBe('')
  })

  it('ignores a response for an older query', async () => {
    let resolveFirst: (items: string[]) => void = () => {}
    const load = vi.fn<Load>().mockImplementation((query) =>
      query.search === 'old'
        ? new Promise((resolve) => {
            resolveFirst = resolve
          })
        : Promise.resolve(['new']),
    )
    const { list, router } = await setup('/items?search=old', load)

    await router.replace('/items?search=new')
    await flushPromises()
    resolveFirst(['old'])
    await flushPromises()

    expect(list.items.value).toEqual(['new'])
    expect(list.loading.value).toBe(false)
  })

  it("shows the API's validation message for an invalid query", async () => {
    const problem = {
      title: 'One or more validation errors occurred.',
      errors: { sort: ['Unknown sort column.'] },
    }
    const { list } = await setup(
      '/items?sort=bogus',
      vi.fn<Load>().mockRejectedValue(new ApiError(400, problem)),
    )

    expect(list.loadError.value).toBe('Unknown sort column.')
  })

  it('does not reload for the next route while leaving the list', async () => {
    const load = vi.fn<Load>().mockResolvedValue([])
    const { router } = await setup('/items', load)

    await router.push('/other?x=1')
    await flushPromises()

    expect(load).toHaveBeenCalledTimes(1)
  })
})
