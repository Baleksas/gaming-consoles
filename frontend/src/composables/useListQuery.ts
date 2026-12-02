import { computed, onBeforeUnmount, ref, watch, type Ref } from 'vue'
import { useRoute, useRouter, type LocationQuery, type LocationQueryValue } from 'vue-router'
import { toFormErrors } from '@/api/http'
import type { SortDirection } from '@/types/api'

const DEFAULT_SORT = 'name'
const SEARCH_DEBOUNCE_MS = 300

export function firstQueryValue(
  value: LocationQueryValue | LocationQueryValue[] | undefined,
): string | undefined {
  const first = Array.isArray(value) ? value[0] : value
  return first ?? undefined
}

// List state lives in the URL so refresh, back and shared links keep it. The page reloads
// whenever the query changes; responses for an older query are ignored.
export function useListQuery<TItem>(load: (query: LocationQuery) => Promise<TItem[]>) {
  const route = useRoute()
  const router = useRouter()

  const items = ref([]) as Ref<TItem[]>
  const loading = ref(true)
  const loadError = ref<string | null>(null)

  const sort = computed(() => firstQueryValue(route.query.sort) ?? DEFAULT_SORT)
  const dir = computed<SortDirection>(() => (route.query.dir === 'desc' ? 'desc' : 'asc'))
  const hasFilters = computed(() =>
    Object.keys(route.query).some((k) => k !== 'sort' && k !== 'dir'),
  )

  // Defaults and empty values are dropped to keep URLs short.
  function setQuery(changes: Record<string, string | undefined>) {
    const query: LocationQuery = { ...route.query }
    for (const [key, value] of Object.entries(changes)) {
      if (value === undefined || value === '') delete query[key]
      else query[key] = value
    }
    return router.replace({ query })
  }

  function toggleSort(column: string) {
    const nextDir = column === sort.value && dir.value === 'asc' ? 'desc' : 'asc'
    return setQuery({
      sort: column === DEFAULT_SORT ? undefined : column,
      dir: nextDir === 'asc' ? undefined : nextDir,
    })
  }

  // The input updates immediately; the URL (and so the request) follows after a pause.
  const search = ref(firstQueryValue(route.query.search) ?? '')
  let searchTimer: ReturnType<typeof setTimeout> | undefined

  watch(search, (value) => {
    clearTimeout(searchTimer)
    searchTimer = setTimeout(() => setQuery({ search: value.trim() }), SEARCH_DEBOUNCE_MS)
  })
  onBeforeUnmount(() => clearTimeout(searchTimer))

  // Keep the input in step when the URL changes from outside (back/forward, links).
  watch(
    () => firstQueryValue(route.query.search) ?? '',
    (value) => {
      if (value !== search.value.trim()) search.value = value
    },
  )

  watch(
    () => route.query,
    async (query, _, onCleanup) => {
      let isCurrent = true
      onCleanup(() => {
        isCurrent = false
      })

      loading.value = true
      loadError.value = null
      try {
        const result = await load(query)
        if (isCurrent) items.value = result
      } catch (e) {
        // A hand-edited URL (e.g. unknown sort) gets the API's validation message.
        if (isCurrent) loadError.value = toFormErrors(e, []).general
      } finally {
        if (isCurrent) loading.value = false
      }
    },
    { immediate: true },
  )

  return { items, loading, loadError, search, sort, dir, hasFilters, setQuery, toggleSort }
}
