import { createRouter, createWebHistory } from 'vue-router'
import ManufacturerEditPage from '@/pages/ManufacturerEditPage.vue'
import ManufacturersListPage from '@/pages/ManufacturersListPage.vue'

const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes: [
    { path: '/', redirect: '/manufacturers' },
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
