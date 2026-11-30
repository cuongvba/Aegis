/**
 * Aegis — LandingHeader
 * ===========================
 * Header công khai cho Landing Page — tự động nhận diện phiên người dùng:
 * - Khi chưa đăng nhập: hiển thị nút Đăng nhập / Bắt đầu ngay
 * - Khi đã đăng nhập: hiển thị Avatar + Dropdown hồ sơ, nút Vào Học tập và Khu Quản trị (nếu có quyền Admin)
 * FSD Layer: pages/landing/components/
 */
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { Menu, X, Shield, LayoutDashboard } from 'lucide-react';
import { AegisBrandLogo } from '@/components/common/AegisBrandLogo';
import { useTenant } from '@/app/providers/TenantProvider';
import { useAuthContext } from '@/app/providers/AuthProvider';
import { LanguageSwitcher } from '@/widgets/app-header/LanguageSwitcher';
import { UserProfileDropdown } from '@/widgets/app-header/UserProfileDropdown';
import { WorkspaceDropdown } from '@/widgets/app-header/WorkspaceDropdown';

export function LandingHeader() {
  const { t } = useTranslation('landing');
  const navigate = useNavigate();
  const { tenantName } = useTenant();
  const { user, isAuthenticated, canAccessAdmin } = useAuthContext();
  const [isMobileOpen, setIsMobileOpen] = useState(false);

  const navLinks = [
    { label: t('nav.features'),     href: '#features' },
    { label: t('nav.cognitiveTriad', 'Hội Đồng AI'), href: '#cognitive-triad' },
    { label: t('nav.battleMatrix'), href: '#battle-matrix' },
    { label: t('nav.gameshows'),    href: '#gameshows' },
    { label: t('nav.pricing'),      href: '#pricing' },
  ];

  return (
    <header className="sticky top-0 z-40 bg-slate-950/80 backdrop-blur-2xl border-b border-slate-800/80">
      <div className="max-w-7xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between gap-4">
        {/* Logo */}
        <button
          onClick={() => navigate('/')}
          className="flex items-center gap-2.5 flex-shrink-0 cursor-pointer"
          aria-label={`${tenantName} — ${t('nav.features')}`}
        >
          <AegisBrandLogo size="md" variant="compact" />
        </button>

        {/* Desktop nav */}
        <nav className="hidden md:flex items-center gap-8" aria-label="Landing navigation">
          {navLinks.map((link) => (
            <a
              key={link.href}
              href={link.href}
              className="text-sm font-semibold text-slate-300 hover:text-white transition-colors cursor-pointer"
            >
              {link.label}
            </a>
          ))}
          <button
            type="button"
            onClick={() => navigate('/office-studio')}
            className="text-sm font-bold text-sky-300 hover:text-white px-3 py-1 rounded-full bg-sky-500/15 border border-sky-400/40 hover:bg-sky-500/25 transition-colors cursor-pointer"
          >
            {t('nav.freeOffice', 'Free Office')}
          </button>
        </nav>

        {/* Right controls */}
        <div className="hidden md:flex items-center gap-3 flex-shrink-0">
          <LanguageSwitcher />

          {isAuthenticated && user ? (
            <>
              <WorkspaceDropdown />
              <UserProfileDropdown />
            </>
          ) : (
            <>
              <button
                onClick={() => navigate('/login')}
                className="px-4 py-2 text-sm font-bold text-slate-300 hover:text-white transition-colors cursor-pointer"
              >
                {t('nav.login')}
              </button>
              <button
                onClick={() => navigate('/register')}
                className="px-4 py-2 text-sm font-bold bg-[var(--brand-gradient)] text-white rounded-full
                           shadow-[var(--tenant-shadow-primary)] transition-all active:scale-95 cursor-pointer hover:brightness-110"
              >
                {t('nav.cta')}
              </button>
            </>
          )}
        </div>

        {/* Mobile toggle */}
        <button
          onClick={() => setIsMobileOpen((v) => !v)}
          className="md:hidden p-2 rounded-lg text-slate-300 hover:bg-slate-800 cursor-pointer"
          aria-label={isMobileOpen ? 'Close menu' : 'Open menu'}
          aria-expanded={isMobileOpen}
        >
          {isMobileOpen ? <X size={22} /> : <Menu size={22} />}
        </button>
      </div>

      {/* Mobile menu */}
      {isMobileOpen && (
        <div className="md:hidden border-t border-slate-800/80 bg-slate-950/95 backdrop-blur-xl px-4 py-4 space-y-3">
          {navLinks.map((link) => (
            <a
              key={link.href}
              href={link.href}
              onClick={() => setIsMobileOpen(false)}
              className="block text-sm font-semibold text-slate-300 hover:text-white transition-colors py-1.5"
            >
              {link.label}
            </a>
          ))}
          <button
            type="button"
            onClick={() => { setIsMobileOpen(false); navigate('/office-studio'); }}
            className="block w-full text-left text-sm font-bold text-sky-300 hover:text-white transition-colors py-1.5 cursor-pointer"
          >
            {t('nav.freeOffice', 'Free Office')}
          </button>

          <div className="flex items-center justify-between pt-2 border-t border-slate-800/80">
            <LanguageSwitcher />
            {isAuthenticated && user && <UserProfileDropdown />}
          </div>

          {isAuthenticated && user ? (
            <div className="space-y-2 pt-1">
              <button
                onClick={() => { setIsMobileOpen(false); navigate('/dashboard'); }}
                className="w-full px-4 py-2.5 text-xs font-bold bg-[var(--brand-gradient)] text-white rounded-2xl shadow-[var(--tenant-shadow-primary)] flex items-center justify-center gap-2 cursor-pointer"
              >
                <LayoutDashboard size={15} />
                <span>Không gian làm việc (Dashboard)</span>
              </button>
            </div>
          ) : (
            <div className="space-y-2">
              <button
                onClick={() => { setIsMobileOpen(false); navigate('/login'); }}
                className="w-full px-3 py-2 text-sm font-bold text-slate-300 hover:text-white text-center cursor-pointer"
              >
                {t('nav.login')}
              </button>
              <button
                onClick={() => { setIsMobileOpen(false); navigate('/register'); }}
                className="w-full px-4 py-2.5 text-sm font-bold bg-[var(--brand-gradient)] text-white rounded-full
                           shadow-[var(--tenant-shadow-primary)] cursor-pointer"
              >
                {t('nav.cta')}
              </button>
            </div>
          )}
        </div>
      )}
    </header>
  );
}
