import { createRouter, createWebHistory, type RouteLocationNormalized } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import AdminLayout from '@/layouts/AdminLayout.vue'

const router = createRouter({
  history: createWebHistory(),
  routes: [
    {
      path: '/login',
      name: 'Login',
      component: () => import('@/views/auth/LoginView.vue'),
      meta: { guest: true }
    },
    {
      path: '/',
      redirect: '/admin'
    },
    {
      path: '/admin',
      component: AdminLayout,
      meta: { requiresAuth: true, requiresAdmin: true },
      children: [
        {
          path: '',
          name: 'AdminDashboard',
          component: () => import('@/views/admin/DashboardView.vue')
        },
        {
          path: 'upload',
          name: 'Upload',
          component: () => import('@/views/video/UploadView.vue')
        },
        {
          path: 'videos',
          name: 'AdminVideos',
          component: () => import('@/views/admin/AdminVideosView.vue')
        },
        {
          path: 'categories',
          name: 'AdminCategories',
          component: () => import('@/views/admin/AdminCategoriesView.vue')
        },
        {
          path: 'storage',
          name: 'AdminStorage',
          component: () => import('@/views/admin/StorageView.vue')
        },
        {
          path: 'transcode',
          name: 'TranscodeMonitor',
          component: () => import('@/views/admin/TranscodeMonitor.vue')
        },
        {
          path: 'settings',
          name: 'AdminSettings',
          component: () => import('@/views/admin/AdminSettingsView.vue')
        },
        {
          path: 'users',
          name: 'AdminUsers',
          component: () => import('@/views/admin/AdminUsersView.vue')
        },
        {
          path: 'apikeys',
          name: 'AdminApiKeys',
          component: () => import('@/views/admin/AdminApiKeysView.vue')
        }
      ]
    },
    {
      path: '/:pathMatch(.*)*',
      redirect: '/admin'
    }
  ]
})

router.beforeEach((to: RouteLocationNormalized) => {
  const authStore = useAuthStore()

  if (to.meta.guest && authStore.isLoggedIn) {
    return { name: 'AdminDashboard' }
  }

  if (to.meta.requiresAuth && !authStore.isLoggedIn) {
    return { name: 'Login', query: { redirect: to.fullPath } }
  }

  if (to.meta.requiresAdmin && !authStore.isAdmin) {
    return { name: 'Login' }
  }
})

export default router
