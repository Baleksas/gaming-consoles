import { createRouter, createWebHistory } from 'vue-router'
import ConsoleEditPage from '@/pages/ConsoleEditPage.vue'
import ConsolesListPage from '@/pages/ConsolesListPage.vue'
import ManufacturerEditPage from '@/pages/ManufacturerEditPage.vue'
import ManufacturersListPage from '@/pages/ManufacturersListPage.vue'
import MapPage from '@/pages/MapPage.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', redirect: '/consoles' },
    { path: '/consoles', name: 'consoles', component: ConsolesListPage },
    { path: '/consoles/new', name: 'console-new', component: ConsoleEditPage },
    {
      path: '/consoles/:id(\\d+)/edit',
      name: 'console-edit',
      component: ConsoleEditPage,
      props: (route) => ({ id: Number(route.params.id) }),
    },
    { path: '/map', name: 'map', component: MapPage },
    { path: '/manufacturers', name: 'manufacturers', component: ManufacturersListPage },
    { path: '/manufacturers/new', name: 'manufacturer-new', component: ManufacturerEditPage },
    {
      path: '/manufacturers/:id(\\d+)/edit',
      name: 'manufacturer-edit',
      component: ManufacturerEditPage,
      props: (route) => ({ id: Number(route.params.id) }),
    },
  ],
})

export default router
